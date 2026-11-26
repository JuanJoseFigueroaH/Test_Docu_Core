using System.Diagnostics.Metrics;

namespace DocuCore.Application.Telemetry;

public sealed class DocuCoreMetrics
{
    public const string MeterName = "DocuCore";

    private readonly Counter<long> _httpRequestsTotal;
    private readonly Counter<long> _httpErrorsTotal;
    private readonly Histogram<double> _httpRequestDuration;
    private readonly Histogram<double> _searchDuration;
    private readonly Histogram<double> _consecutiveAllocationDuration;
    private readonly Counter<long> _consecutiveContentionTotal;
    private readonly Counter<long> _consecutiveErrorsTotal;
    private readonly Counter<long> _cacheHitsTotal;
    private readonly Counter<long> _cacheMissesTotal;
    private readonly Counter<long> _cacheErrorsTotal;
    private readonly Counter<long> _documentUploadsTotal;
    private readonly Counter<long> _documentDownloadsTotal;
    private readonly Counter<long> _documentUploadErrorsTotal;
    private readonly Histogram<double> _documentUploadDuration;

    public DocuCoreMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _httpRequestsTotal = meter.CreateCounter<long>(
            "docucore.http.requests.total", "requests", "Total HTTP requests");
        _httpErrorsTotal = meter.CreateCounter<long>(
            "docucore.http.errors.total", "errors", "Total HTTP error responses (4xx/5xx)");
        _httpRequestDuration = meter.CreateHistogram<double>(
            "docucore.http.request.duration", "ms", "HTTP request duration");

        _searchDuration = meter.CreateHistogram<double>(
            "docucore.search.duration", "ms", "Advanced search query duration");

        _consecutiveAllocationDuration = meter.CreateHistogram<double>(
            "docucore.consecutive.allocation.duration", "ms", "Consecutive number allocation duration");
        _consecutiveContentionTotal = meter.CreateCounter<long>(
            "docucore.consecutive.contention.total", "events", "Consecutive allocation contention events");
        _consecutiveErrorsTotal = meter.CreateCounter<long>(
            "docucore.consecutive.errors.total", "errors", "Consecutive allocation errors");

        _cacheHitsTotal = meter.CreateCounter<long>(
            "docucore.cache.hits.total", "hits", "Cache hit count");
        _cacheMissesTotal = meter.CreateCounter<long>(
            "docucore.cache.misses.total", "misses", "Cache miss count");
        _cacheErrorsTotal = meter.CreateCounter<long>(
            "docucore.cache.errors.total", "errors", "Cache operation error count");

        _documentUploadsTotal = meter.CreateCounter<long>(
            "docucore.documents.uploads.total", "uploads", "Total document uploads");
        _documentDownloadsTotal = meter.CreateCounter<long>(
            "docucore.documents.downloads.total", "downloads", "Total document downloads");
        _documentUploadErrorsTotal = meter.CreateCounter<long>(
            "docucore.documents.upload.errors.total", "errors", "Document upload errors");
        _documentUploadDuration = meter.CreateHistogram<double>(
            "docucore.documents.upload.duration", "ms", "Document upload duration");
    }

    public void RecordHttpRequest(string method, string route, int statusCode, double durationMs)
    {
        var tags = new KeyValuePair<string, object?>[]
        {
            new("http.method", method),
            new("http.route", route),
            new("http.status_code", statusCode)
        };
        _httpRequestsTotal.Add(1, tags);
        _httpRequestDuration.Record(durationMs, tags);
        if (statusCode >= 400)
            _httpErrorsTotal.Add(1, tags);
    }

    public void RecordSearchDuration(double durationMs, int resultCount)
    {
        _searchDuration.Record(durationMs,
            new KeyValuePair<string, object?>("result.count", resultCount));
    }

    public void RecordConsecutiveAllocation(double durationMs, string recordTypePrefix)
    {
        _consecutiveAllocationDuration.Record(durationMs,
            new KeyValuePair<string, object?>("record_type.prefix", recordTypePrefix));
    }

    public void RecordConsecutiveContention(string recordTypePrefix)
    {
        _consecutiveContentionTotal.Add(1,
            new KeyValuePair<string, object?>("record_type.prefix", recordTypePrefix));
    }

    public void RecordConsecutiveError(string recordTypePrefix)
    {
        _consecutiveErrorsTotal.Add(1,
            new KeyValuePair<string, object?>("record_type.prefix", recordTypePrefix));
    }

    public void RecordCacheHit(string keyPattern)
    {
        _cacheHitsTotal.Add(1,
            new KeyValuePair<string, object?>("cache.key_pattern", keyPattern));
    }

    public void RecordCacheMiss(string keyPattern)
    {
        _cacheMissesTotal.Add(1,
            new KeyValuePair<string, object?>("cache.key_pattern", keyPattern));
    }

    public void RecordCacheError(string operation)
    {
        _cacheErrorsTotal.Add(1,
            new KeyValuePair<string, object?>("cache.operation", operation));
    }

    public void RecordDocumentUpload(double durationMs, long fileSizeBytes, bool success)
    {
        if (success)
        {
            _documentUploadsTotal.Add(1);
            _documentUploadDuration.Record(durationMs,
                new KeyValuePair<string, object?>("file.size_bytes", fileSizeBytes));
        }
        else
        {
            _documentUploadErrorsTotal.Add(1);
        }
    }

    public void RecordDocumentDownload()
    {
        _documentDownloadsTotal.Add(1);
    }
}
