using System.ComponentModel.DataAnnotations;

namespace Laraue.Apps.Storage.Services.Buckets;

/// <summary>
/// The bucket originals are kept in (section <c>Bucket</c>): a Cloudflare R2 bucket of its own (BRD-400), separate
/// from the restic backup bucket, reached through the S3-compatible API with an access key limited to this bucket.
/// The internal host's key needs to write and delete files, the public host's only to read.
/// </summary>
public class FileBucketOptions
{
    /// <summary>
    /// The S3 endpoint, e.g. <c>https://&lt;account id&gt;.r2.cloudflarestorage.com</c>.
    /// </summary>
    [Required]
    [Url]
    public required string ServiceUrl { get; set; }

    /// <summary>
    /// The region requests are signed for: <c>auto</c> for R2.
    /// </summary>
    [Required]
    public required string Region { get; set; }

    [Required]
    public required string BucketName { get; set; }

    /// <summary>
    /// The application key id (the S3 access key).
    /// </summary>
    [Required]
    public required string KeyId { get; set; }

    /// <summary>
    /// The application key (the S3 secret key).
    /// </summary>
    [Required]
    public required string ApplicationKey { get; set; }
}
