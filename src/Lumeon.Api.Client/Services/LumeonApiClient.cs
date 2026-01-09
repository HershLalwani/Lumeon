using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Lumeon.Api.Client.DTOs;
using Lumeon.Api.Client.Exceptions;

namespace Lumeon.Api.Client.Services;

/// <summary>
/// HTTP client for Lumeon Python backend API
/// </summary>
public class LumeonApiClient : ILumeonApiClient
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;

    public LumeonApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;

        // Configure JSON serialization to match Python backend (snake_case)
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
    }

    /// <summary>
    /// Check backend health status
    /// </summary>
    public async Task<HealthResponseDto> CheckHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/v1/health", cancellationToken);
            response.EnsureSuccessStatusCode();

            var health = await response.Content.ReadFromJsonAsync<HealthResponseDto>(_jsonOptions, cancellationToken);

            if (health == null)
            {
                throw new LumeonApiException("Failed to deserialize health response");
            }

            return health;
        }
        catch (HttpRequestException ex)
        {
            throw new LumeonApiException("Failed to connect to backend. Is the server running?", ex);
        }
        catch (Exception ex) when (ex is not LumeonApiException)
        {
            throw new LumeonApiException($"Health check failed: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Analyze CT scan for radiologic findings
    /// </summary>
    public async Task<AnalysisResponseDto> AnalyzeCTScanAsync(
        IEnumerable<string> dicomFiles,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var files = dicomFiles.ToList();
            if (!files.Any())
            {
                throw new ArgumentException("No DICOM files provided", nameof(dicomFiles));
            }

            // Validate files exist
            foreach (var filePath in files)
            {
                if (!File.Exists(filePath))
                {
                    throw new FileNotFoundException($"DICOM file not found: {filePath}");
                }
            }

            // Create multipart form data
            using var content = new MultipartFormDataContent();

            // Add each DICOM file
            for (int i = 0; i < files.Count; i++)
            {
                var filePath = files[i];
                var fileContent = new ByteArrayContent(await File.ReadAllBytesAsync(filePath, cancellationToken));
                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/dicom");
                content.Add(fileContent, "files", Path.GetFileName(filePath));

                // Report upload progress
                progress?.Report((i + 1) * 30 / files.Count); // 0-30% for upload
            }

            progress?.Report(30); // Upload complete, inference starting

            // Send request
            var response = await _httpClient.PostAsync("/api/v1/analysis/analyze", content, cancellationToken);

            // Check response
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new LumeonApiException(
                    $"Analysis failed with status {response.StatusCode}",
                    (int)response.StatusCode,
                    errorBody
                );
            }

            progress?.Report(95); // Almost done

            // Deserialize response
            var result = await response.Content.ReadFromJsonAsync<AnalysisResponseDto>(_jsonOptions, cancellationToken);

            if (result == null)
            {
                throw new LumeonApiException("Failed to deserialize analysis response");
            }

            progress?.Report(100); // Complete

            return result;
        }
        catch (Exception ex) when (ex is not LumeonApiException)
        {
            throw new LumeonApiException($"Analysis request failed: {ex.Message}", ex);
        }
    }
}
