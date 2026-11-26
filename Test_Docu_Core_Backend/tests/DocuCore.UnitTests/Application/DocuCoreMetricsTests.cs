using System.Diagnostics.Metrics;
using DocuCore.Application.Telemetry;
using FluentAssertions;

namespace DocuCore.UnitTests.Application;

public sealed class DocuCoreMetricsTests : IDisposable
{
    private readonly IMeterFactory _meterFactory;
    private readonly DocuCoreMetrics _metrics;
    private readonly MeterListener _listener;
    private readonly List<string> _recordedInstruments = [];

    public DocuCoreMetricsTests()
    {
        _meterFactory = new TestMeterFactory();
        _metrics = new DocuCoreMetrics(_meterFactory);
        _listener = new MeterListener();
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == DocuCoreMetrics.MeterName)
                listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, state) =>
        {
            _recordedInstruments.Add(instrument.Name);
        });
        _listener.SetMeasurementEventCallback<double>((instrument, measurement, tags, state) =>
        {
            _recordedInstruments.Add(instrument.Name);
        });
        _listener.Start();
    }

    [Fact]
    public void MeterName_ShouldBeDocuCore()
    {
        DocuCoreMetrics.MeterName.Should().Be("DocuCore");
    }

    [Fact]
    public void RecordHttpRequest_ShouldRecordMetrics()
    {
        _metrics.RecordHttpRequest("GET", "/api/test", 200, 15.5);

        _recordedInstruments.Should().Contain("docucore.http.requests.total");
        _recordedInstruments.Should().Contain("docucore.http.request.duration");
    }

    [Fact]
    public void RecordHttpRequest_WithErrorStatus_ShouldRecordError()
    {
        _metrics.RecordHttpRequest("POST", "/api/test", 500, 100.0);

        _recordedInstruments.Should().Contain("docucore.http.errors.total");
    }

    [Fact]
    public void RecordHttpRequest_WithSuccessStatus_ShouldNotRecordError()
    {
        _recordedInstruments.Clear();
        _metrics.RecordHttpRequest("GET", "/api/test", 200, 10.0);

        _recordedInstruments.Should().NotContain("docucore.http.errors.total");
    }

    [Fact]
    public void RecordSearchDuration_ShouldRecord()
    {
        _metrics.RecordSearchDuration(50.0, 10);

        _recordedInstruments.Should().Contain("docucore.search.duration");
    }

    [Fact]
    public void RecordConsecutiveAllocation_ShouldRecord()
    {
        _metrics.RecordConsecutiveAllocation(5.0, "EMP");

        _recordedInstruments.Should().Contain("docucore.consecutive.allocation.duration");
    }

    [Fact]
    public void RecordConsecutiveContention_ShouldRecord()
    {
        _metrics.RecordConsecutiveContention("EMP");

        _recordedInstruments.Should().Contain("docucore.consecutive.contention.total");
    }

    [Fact]
    public void RecordConsecutiveError_ShouldRecord()
    {
        _metrics.RecordConsecutiveError("EMP");

        _recordedInstruments.Should().Contain("docucore.consecutive.errors.total");
    }

    [Fact]
    public void RecordCacheHit_ShouldRecord()
    {
        _metrics.RecordCacheHit("record-type:*");

        _recordedInstruments.Should().Contain("docucore.cache.hits.total");
    }

    [Fact]
    public void RecordCacheMiss_ShouldRecord()
    {
        _metrics.RecordCacheMiss("record-type:*");

        _recordedInstruments.Should().Contain("docucore.cache.misses.total");
    }

    [Fact]
    public void RecordCacheError_ShouldRecord()
    {
        _metrics.RecordCacheError("GET");

        _recordedInstruments.Should().Contain("docucore.cache.errors.total");
    }

    [Fact]
    public void RecordDocumentUpload_Success_ShouldRecordUploadAndDuration()
    {
        _metrics.RecordDocumentUpload(250.0, 1024 * 1024, success: true);

        _recordedInstruments.Should().Contain("docucore.documents.uploads.total");
        _recordedInstruments.Should().Contain("docucore.documents.upload.duration");
    }

    [Fact]
    public void RecordDocumentUpload_Failure_ShouldRecordError()
    {
        _recordedInstruments.Clear();
        _metrics.RecordDocumentUpload(100.0, 1024, success: false);

        _recordedInstruments.Should().Contain("docucore.documents.upload.errors.total");
        _recordedInstruments.Should().NotContain("docucore.documents.uploads.total");
    }

    [Fact]
    public void RecordDocumentDownload_ShouldRecord()
    {
        _metrics.RecordDocumentDownload();

        _recordedInstruments.Should().Contain("docucore.documents.downloads.total");
    }

    public void Dispose()
    {
        _listener.Dispose();
    }

    private sealed class TestMeterFactory : IMeterFactory
    {
        private readonly List<Meter> _meters = [];

        public Meter Create(MeterOptions options)
        {
            var meter = new Meter(options.Name, options.Version);
            _meters.Add(meter);
            return meter;
        }

        public void Dispose()
        {
            foreach (var meter in _meters)
                meter.Dispose();
        }
    }
}
