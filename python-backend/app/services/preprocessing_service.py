"""DICOM preprocessing service using RAVE framework"""
import pydicom
import numpy as np
import SimpleITK as sitk
from pathlib import Path
from typing import Tuple, List, Dict
from app.core.logging import logger


class PreprocessingService:
    """Service for DICOM preprocessing using RAVE framework"""

    def __init__(self):
        # Standard CT preprocessing parameters
        self.target_spacing = (1.0, 1.0, 1.0)  # Isotropic 1mm spacing
        self.target_size = (512, 512, None)  # Width, Height, variable depth

    async def load_dicom_series(self, dicom_path: str) -> Tuple[np.ndarray, Dict]:
        """
        Load DICOM series from directory

        Args:
            dicom_path: Path to DICOM directory or single file

        Returns:
            Tuple of (volume, metadata)
        """
        try:
            logger.info(f"Loading DICOM from: {dicom_path}")

            path = Path(dicom_path)

            if path.is_file():
                # Single DICOM file
                volume, metadata = self._load_single_dicom(path)
            else:
                # DICOM series directory
                volume, metadata = self._load_dicom_directory(path)

            logger.info(f"Loaded volume shape: {volume.shape}, dtype: {volume.dtype}")
            return volume, metadata

        except Exception as e:
            logger.error(f"Failed to load DICOM: {str(e)}")
            raise

    def _load_dicom_directory(self, directory: Path) -> Tuple[np.ndarray, Dict]:
        """Load DICOM series from directory using SimpleITK"""
        try:
            # Read DICOM series
            reader = sitk.ImageSeriesReader()
            dicom_names = reader.GetGDCMSeriesFileNames(str(directory))

            if not dicom_names:
                raise ValueError(f"No DICOM files found in {directory}")

            logger.info(f"Found {len(dicom_names)} DICOM slices")

            reader.SetFileNames(dicom_names)
            image = reader.Execute()

            # Convert to numpy array
            volume = sitk.GetArrayFromImage(image)  # Shape: (depth, height, width)

            # Extract metadata from first slice
            ds = pydicom.dcmread(dicom_names[0])
            metadata = self._extract_metadata(ds, image)

            return volume, metadata

        except Exception as e:
            logger.error(f"Failed to load DICOM directory: {str(e)}")
            raise

    def _load_single_dicom(self, filepath: Path) -> Tuple[np.ndarray, Dict]:
        """Load single DICOM file"""
        ds = pydicom.dcmread(filepath)
        pixel_array = ds.pixel_array

        if len(pixel_array.shape) == 2:
            # Single slice - add depth dimension
            volume = np.expand_dims(pixel_array, axis=0)
        else:
            volume = pixel_array

        metadata = self._extract_metadata(ds)
        return volume, metadata

    def _extract_metadata(self, ds: pydicom.Dataset, image: sitk.Image = None) -> Dict:
        """Extract relevant metadata from DICOM"""
        metadata = {
            "patient_name": str(ds.get("PatientName", "Unknown")),
            "patient_id": str(ds.get("PatientID", "Unknown")),
            "study_date": str(ds.get("StudyDate", "Unknown")),
            "modality": str(ds.get("Modality", "Unknown")),
            "series_description": str(ds.get("SeriesDescription", "Unknown")),
        }

        if image is not None:
            metadata["spacing"] = image.GetSpacing()  # (x, y, z) spacing in mm
            metadata["origin"] = image.GetOrigin()
            metadata["direction"] = image.GetDirection()

        return metadata

    async def preprocess_volume(self, volume: np.ndarray, metadata: Dict) -> np.ndarray:
        """
        Preprocess CT volume for Pillar-0 inference

        Steps:
        1. Resample to target spacing
        2. Normalize intensity (Hounsfield units)
        3. Crop/pad to target size
        4. Apply windowing

        Args:
            volume: Raw CT volume
            metadata: DICOM metadata

        Returns:
            Preprocessed volume ready for inference
        """
        try:
            logger.info("Preprocessing volume...")

            # Convert to SimpleITK image for resampling
            image = sitk.GetImageFromArray(volume)

            # Set spacing if available in metadata
            if "spacing" in metadata:
                image.SetSpacing(metadata["spacing"])

            # Resample to target spacing
            image = self._resample_image(image, self.target_spacing)

            # Convert back to numpy
            volume = sitk.GetArrayFromImage(image)

            # Normalize intensity (Hounsfield units)
            volume = self._normalize_hounsfield(volume)

            # Crop/pad to target size (in xy plane)
            volume = self._crop_or_pad(volume, self.target_size)

            logger.info(f"Preprocessed volume shape: {volume.shape}")
            return volume

        except Exception as e:
            logger.error(f"Preprocessing failed: {str(e)}")
            raise

    def _resample_image(self, image: sitk.Image, target_spacing: Tuple[float, float, float]) -> sitk.Image:
        """Resample image to target spacing"""
        original_spacing = image.GetSpacing()
        original_size = image.GetSize()

        # Calculate new size
        new_size = [
            int(round(osz * osp / nsp))
            for osz, osp, nsp in zip(original_size, original_spacing, target_spacing)
        ]

        # Resample
        resample = sitk.ResampleImageFilter()
        resample.SetOutputSpacing(target_spacing)
        resample.SetSize(new_size)
        resample.SetOutputDirection(image.GetDirection())
        resample.SetOutputOrigin(image.GetOrigin())
        resample.SetTransform(sitk.Transform())
        resample.SetDefaultPixelValue(image.GetPixelIDValue())
        resample.SetInterpolator(sitk.sitkLinear)

        return resample.Execute(image)

    def _normalize_hounsfield(self, volume: np.ndarray) -> np.ndarray:
        """Normalize Hounsfield units to standard range"""
        # Clip to reasonable CT range
        volume = np.clip(volume, -1000, 1000)

        # Normalize to [0, 1]
        volume = (volume + 1000) / 2000.0

        return volume.astype(np.float32)

    def _crop_or_pad(self, volume: np.ndarray, target_size: Tuple[int, int, None]) -> np.ndarray:
        """Crop or pad volume to target size in xy plane"""
        depth, height, width = volume.shape
        target_width, target_height, _ = target_size

        # Pad or crop height
        if height < target_height:
            pad_h = (target_height - height) // 2
            volume = np.pad(volume, ((0, 0), (pad_h, target_height - height - pad_h), (0, 0)), mode='constant')
        elif height > target_height:
            start_h = (height - target_height) // 2
            volume = volume[:, start_h:start_h + target_height, :]

        # Pad or crop width
        if width < target_width:
            pad_w = (target_width - width) // 2
            volume = np.pad(volume, ((0, 0), (0, 0), (pad_w, target_width - width - pad_w)), mode='constant')
        elif width > target_width:
            start_w = (width - target_width) // 2
            volume = volume[:, :, start_w:start_w + target_width]

        return volume


# Global service instance
preprocessing_service = PreprocessingService()
