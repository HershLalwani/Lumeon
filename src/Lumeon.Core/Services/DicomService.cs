using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FellowOakDicom;
using FellowOakDicom.Imaging;
using FellowOakDicom.Imaging.Render;
using Lumeon.Core.Models;

namespace Lumeon.Core.Services;

/// <summary>
/// Service for loading and processing DICOM files
/// </summary>
public class DicomService : IDicomService
{
    /// <summary>
    /// Load DICOM series from directory or file
    /// </summary>
    public async Task<VolumeData> LoadDicomSeriesAsync(
        string path,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        progress?.Report(0);

        // Get DICOM files
        var dicomFiles = new List<string>();

        if (Directory.Exists(path))
        {
            dicomFiles = GetDicomFiles(path);
        }
        else if (File.Exists(path))
        {
            dicomFiles.Add(path);
        }
        else
        {
            throw new FileNotFoundException($"Path not found: {path}");
        }

        if (dicomFiles.Count == 0)
        {
            throw new InvalidOperationException("No DICOM files found");
        }

        progress?.Report(10);

        // Load and sort DICOM files
        var dicomDatasets = new List<(DicomFile file, int instanceNumber)>();

        foreach (var filePath in dicomFiles)
        {
            var dicomFile = await DicomFile.OpenAsync(filePath);
            var instanceNumber = dicomFile.Dataset.GetSingleValueOrDefault(DicomTag.InstanceNumber, 0);
            dicomDatasets.Add((dicomFile, instanceNumber));
        }

        // Sort by instance number
        dicomDatasets = dicomDatasets.OrderBy(x => x.instanceNumber).ToList();

        progress?.Report(30);

        // Extract metadata from first file
        var firstFile = dicomDatasets[0].file;
        var metadata = ExtractMetadata(firstFile, dicomFiles.Count);

        // Extract volume data
        var volumeData = await ExtractVolumeDataAsync(dicomDatasets.Select(x => x.file).ToList(), progress, cancellationToken);
        volumeData.Metadata = metadata;

        progress?.Report(100);

        return volumeData;
    }

    /// <summary>
    /// Get list of DICOM files in directory
    /// </summary>
    public List<string> GetDicomFiles(string directoryPath)
    {
        if (!Directory.Exists(directoryPath))
        {
            return new List<string>();
        }

        var dicomFiles = new List<string>();

        // Search for DICOM files (common extensions)
        var extensions = new[] { "*.dcm", "*.dicom", "*.*" };

        foreach (var extension in extensions)
        {
            var files = Directory.GetFiles(directoryPath, extension, SearchOption.AllDirectories);
            foreach (var file in files)
            {
                // Try to verify it's a DICOM file
                try
                {
                    var dicomFile = DicomFile.Open(file);
                    dicomFiles.Add(file);
                }
                catch
                {
                    // Not a valid DICOM file, skip
                }
            }
        }

        return dicomFiles.Distinct().ToList();
    }

    /// <summary>
    /// Extract metadata from DICOM file
    /// </summary>
    private DicomMetadata ExtractMetadata(DicomFile dicomFile, int sliceCount)
    {
        var dataset = dicomFile.Dataset;

        return new DicomMetadata
        {
            PatientName = dataset.GetSingleValueOrDefault(DicomTag.PatientName, "Unknown"),
            PatientId = dataset.GetSingleValueOrDefault(DicomTag.PatientID, "Unknown"),
            StudyDate = dataset.GetSingleValueOrDefault(DicomTag.StudyDate, "Unknown"),
            StudyDescription = dataset.GetSingleValueOrDefault(DicomTag.StudyDescription, string.Empty),
            SeriesDescription = dataset.GetSingleValueOrDefault(DicomTag.SeriesDescription, string.Empty),
            Modality = dataset.GetSingleValueOrDefault(DicomTag.Modality, "Unknown"),
            NumberOfSlices = sliceCount,
            SliceThickness = dataset.GetSingleValueOrDefault(DicomTag.SliceThickness, 0.0),
            PixelSpacingX = GetPixelSpacing(dataset, 0),
            PixelSpacingY = GetPixelSpacing(dataset, 1),
            Rows = dataset.GetSingleValueOrDefault(DicomTag.Rows, (ushort)0),
            Columns = dataset.GetSingleValueOrDefault(DicomTag.Columns, (ushort)0)
        };
    }

    /// <summary>
    /// Get pixel spacing from DICOM dataset
    /// </summary>
    private double GetPixelSpacing(DicomDataset dataset, int index)
    {
        try
        {
            var spacing = dataset.GetValues<double>(DicomTag.PixelSpacing);
            return spacing.Length > index ? spacing[index] : 1.0;
        }
        catch
        {
            return 1.0;
        }
    }

    /// <summary>
    /// Extract 3D volume data from DICOM series
    /// </summary>
    private async Task<VolumeData> ExtractVolumeDataAsync(
        List<DicomFile> dicomFiles,
        IProgress<int>? progress,
        CancellationToken cancellationToken)
    {
        var firstDataset = dicomFiles[0].Dataset;
        var rows = firstDataset.GetSingleValue<ushort>(DicomTag.Rows);
        var columns = firstDataset.GetSingleValue<ushort>(DicomTag.Columns);
        var depth = dicomFiles.Count;

        // Get spacing
        var pixelSpacing = GetPixelSpacing(firstDataset, 0);
        var sliceThickness = firstDataset.GetSingleValueOrDefault(DicomTag.SliceThickness, 1.0);

        // Get window/level
        var windowCenter = firstDataset.GetSingleValueOrDefault(DicomTag.WindowCenter, 40);
        var windowWidth = firstDataset.GetSingleValueOrDefault(DicomTag.WindowWidth, 400);

        // Create volume array
        var voxelData = new float[columns * rows * depth];

        // Extract pixel data from each slice
        for (int z = 0; z < depth; z++)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var dataset = dicomFiles[z].Dataset;

            // Get rescale parameters
            var rescaleSlope = dataset.GetSingleValueOrDefault(DicomTag.RescaleSlope, 1.0);
            var rescaleIntercept = dataset.GetSingleValueOrDefault(DicomTag.RescaleIntercept, 0.0);

            // Get pixel data directly from dataset
            var pixelData = DicomPixelData.Create(dataset);
            var frame = pixelData.GetFrame(0);

            // Get the raw pixel data as bytes
            var buffer = frame.Data;

            // Determine bytes per pixel based on bits allocated
            var bitsAllocated = dataset.GetSingleValueOrDefault(DicomTag.BitsAllocated, (ushort)16);
            var bytesPerPixel = bitsAllocated / 8;
            var isSigned = dataset.GetSingleValueOrDefault(DicomTag.PixelRepresentation, (ushort)0) == 1;

            // Extract and convert pixel values
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    int pixelIndex = (y * columns + x) * bytesPerPixel;
                    double pixelValue;

                    // Read pixel value based on bit depth and signedness
                    if (bytesPerPixel == 2)
                    {
                        if (isSigned)
                            pixelValue = BitConverter.ToInt16(buffer, pixelIndex);
                        else
                            pixelValue = BitConverter.ToUInt16(buffer, pixelIndex);
                    }
                    else
                    {
                        pixelValue = buffer[pixelIndex];
                    }

                    // Apply rescale to get Hounsfield units
                    var hounsfield = pixelValue * rescaleSlope + rescaleIntercept;

                    int index = z * (columns * rows) + y * columns + x;
                    voxelData[index] = (float)hounsfield;
                }
            }

            // Report progress
            var progressPercent = 30 + (z + 1) * 70 / depth;
            progress?.Report(progressPercent);
        }

        return new VolumeData
        {
            Width = columns,
            Height = rows,
            Depth = depth,
            VoxelData = voxelData,
            VoxelSpacingX = (float)pixelSpacing,
            VoxelSpacingY = (float)pixelSpacing,
            VoxelSpacingZ = (float)sliceThickness,
            WindowCenter = windowCenter,
            WindowWidth = windowWidth
        };
    }
}
