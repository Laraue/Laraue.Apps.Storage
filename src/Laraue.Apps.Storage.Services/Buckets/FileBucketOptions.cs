using System.ComponentModel.DataAnnotations;

namespace Laraue.Apps.Storage.Services.Buckets;

/// <summary>
/// The bucket originals are kept in (section <c>Bucket</c>): an S3-compatible bucket of its own - Backblaze B2, or
/// Cloudflare R2 (BRD-400) - separate from the restic backup bucket, with an access key limited to this bucket. The
/// key needs to delete files too, and to list them while <see cref="KeepsVersions"/> is on:
/// <see cref="S3FileBucket.Delete"/> removes every version.
/// </summary>
public class FileBucketOptions
{
    /// <summary>
    /// The S3 endpoint, e.g. <c>https://s3.eu-central-003.backblazeb2.com</c>.
    /// </summary>
    [Required]
    [Url]
    public required string ServiceUrl { get; set; }

    /// <summary>
    /// The region in <see cref="ServiceUrl"/>, e.g. <c>eu-central-003</c>; requests are signed for it.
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

    /// <summary>
    /// Whether the bucket keeps every version of a file, so that deleting a file means deleting each of its versions.
    /// B2 does (and DeleteObject alone only hides the file), so set it to true there; Cloudflare R2 has no versions
    /// and doesn't list them. Default false: the bucket is R2.
    /// </summary>
    public bool KeepsVersions { get; set; }
}
