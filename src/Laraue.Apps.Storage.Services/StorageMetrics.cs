using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Laraue.Apps.Storage.Services;

/// <summary>
/// Meter <c>Laraue.Apps.Storage</c>, exported on <c>/_metrics</c>:
/// <c>storage_uploads_total{result}</c> (stored, deduplicated, quota_exceeded) and
/// <c>storage_bucket_failures_total{operation}</c> (write, delete) - what the bucket alert watches - and, in the
/// public host, <c>storage_public_reads_total{result}</c> (served, not_found). Every
/// label value starts at zero so <c>increase()</c> sees the first event.
/// <c>storage_step_duration_seconds{step}</c> times the parts of a slow call: an upload's hash, preview, bucket
/// writes and database commit, and the public host's bucket read (see <see cref="Steps"/>).
/// </summary>
public sealed class StorageMetrics
{
    public const string MeterName = "Laraue.Apps.Storage";

    private readonly Counter<long> _uploads;
    private readonly Counter<long> _bucketFailures;
    private readonly Counter<long> _publicReads;
    private readonly Histogram<double> _stepDuration;

    public StorageMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _uploads = meter.CreateCounter<long>("storage.uploads", description: "Uploads by result.");
        _bucketFailures = meter.CreateCounter<long>(
            "storage.bucket.failures",
            description: "Failed writes and deletes of stored files.");

        _publicReads = meter.CreateCounter<long>(
            "storage.public.reads",
            description: "Files the public host was asked for, by result: served (a Cloudflare cache miss) or not_found.");

        // Seconds, so the default buckets (made for milliseconds) would put every step in the first one.
        _stepDuration = meter.CreateHistogram<double>(
            "storage.step.duration",
            unit: "s",
            description: "How long one step of an upload or a public read took.",
            advice: new InstrumentAdvice<double>
            {
                HistogramBucketBoundaries = [0.01, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30],
            });

        foreach (var result in new[] { PublicReadResults.Served, PublicReadResults.NotFound })
            _publicReads.Add(0, new KeyValuePair<string, object?>("result", result));

        foreach (var result in new[] { UploadResults.Stored, UploadResults.Deduplicated, UploadResults.QuotaExceeded })
            _uploads.Add(0, new KeyValuePair<string, object?>("result", result));

        foreach (var operation in new[] { BucketOperations.Write, BucketOperations.Delete })
            _bucketFailures.Add(0, new KeyValuePair<string, object?>("operation", operation));
    }

    public void RecordUpload(string result)
    {
        _uploads.Add(1, new KeyValuePair<string, object?>("result", result));
    }

    public void RecordPublicRead(string result)
    {
        _publicReads.Add(1, new KeyValuePair<string, object?>("result", result));
    }

    /// <summary>
    /// Starts timing a step; disposing the result records it, also when the step throws.
    /// </summary>
    public StepTimer TimeStep(string step)
    {
        return new StepTimer(_stepDuration, step);
    }

    public void RecordBucketFailure(string operation)
    {
        _bucketFailures.Add(1, new KeyValuePair<string, object?>("operation", operation));
    }

    public static class UploadResults
    {
        public const string Stored = "stored";
        public const string Deduplicated = "deduplicated";
        public const string QuotaExceeded = "quota_exceeded";
    }

    public static class PublicReadResults
    {
        public const string Served = "served";
        public const string NotFound = "not_found";
    }

    public static class BucketOperations
    {
        public const string Write = "write";
        public const string Delete = "delete";
    }

    public static class Steps
    {
        public const string Hash = "hash";
        public const string Preview = "preview";
        public const string BucketWriteOriginal = "bucket_write_original";
        public const string BucketWritePreview = "bucket_write_preview";
        public const string DatabaseCommit = "database_commit";
        public const string BucketRead = "bucket_read";
    }

    public readonly struct StepTimer(Histogram<double> histogram, string step) : IDisposable
    {
        private readonly long _startedAt = Stopwatch.GetTimestamp();

        public void Dispose()
        {
            histogram.Record(
                Stopwatch.GetElapsedTime(_startedAt).TotalSeconds,
                new KeyValuePair<string, object?>("step", step));
        }
    }
}
