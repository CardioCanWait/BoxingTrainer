using System.Collections.Concurrent;
using System.Text;
using Ccw.Boxing.BoxingTrainer.Domain.UserData;

namespace Ccw.Boxing.BoxingTrainer.Adapters.Driven.Features.UserData.Infrastructure;

/// <summary>
/// One JSON document file shared by the user-data adapters: serialises access with a lock that is shared by every instance for the same file path
/// (read-modify-write is therefore atomic within the process, even if several adapter instances are created for one location), writes atomically (temp file flushed to disk, then renamed over the target, so a crash
/// leaves either the old or the new document, never a torn one) and translates I/O failures into <see cref="UserDataStoreException"/>
/// (<see cref="UserDataStoreError.Unavailable"/>). A missing file means "no data yet".
/// Reads never modify anything. An update that finds an unreadable document keeps it safe: a document of an unsupported (newer) schema version is
/// never touched and the update fails, while a corrupt one is renamed to <c>&lt;file&gt;.corrupt</c> (replacing an older quarantine copy) so the user
/// can start fresh without the damaged bytes being destroyed.
/// </summary>
internal sealed class JsonDocumentFile(string path)
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>One lock per canonical file path for the whole process; entries are tiny and the set of user-data files is fixed, so they are never removed.</summary>
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new(StringComparer.OrdinalIgnoreCase);

    private readonly SemaphoreSlim _gate = Gates.GetOrAdd(Path.GetFullPath(path), _ => new SemaphoreSlim(1, 1));

    /// <summary>Reads and parses the document; returns <paramref name="whenMissing"/> when the file does not exist.</summary>
    public async Task<T> ReadAsync<T>(Func<string, T> parse, T whenMissing, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var text = await ReadTextAsync(cancellationToken).ConfigureAwait(false);
            return text is null ? whenMissing : parse(text);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Replaces the document with <paramref name="next"/> applied to the current content (<paramref name="whenMissing"/> when there is none or it was
    /// quarantined as corrupt). Fails with <see cref="UserDataStoreError.UnsupportedSchemaVersion"/> without touching the file when it was written by
    /// a newer schema.
    /// </summary>
    public async Task UpdateAsync<T>(Func<string, T> parse, T whenMissing, Func<T, string> next, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var text = await ReadTextAsync(cancellationToken).ConfigureAwait(false);
            var current = whenMissing;
            if (text is not null)
            {
                try
                {
                    current = parse(text);
                }
                catch (UserDataStoreException ex) when (ex.Error != UserDataStoreError.UnsupportedSchemaVersion)
                {
                    Quarantine();
                }
            }

            await WriteAtomicAsync(next(current), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<string?> ReadTextAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await File.ReadAllTextAsync(path, Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw Unavailable("read", ex);
        }
    }

    private async Task WriteAtomicAsync(string text, CancellationToken cancellationToken)
    {
        var temp = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, useAsync: true);
            await using (stream.ConfigureAwait(false))
            {
                await stream.WriteAsync(Utf8NoBom.GetBytes(text), cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw Unavailable("write", ex);
        }
        catch (OperationCanceledException)
        {
            TryDelete(temp);
            throw;
        }
    }

    private void Quarantine()
    {
        try
        {
            File.Move(path, path + ".corrupt", overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw Unavailable("quarantine", ex);
        }
    }

    private static void TryDelete(string file)
    {
        try
        {
            File.Delete(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort: a leftover temp file is overwritten by the next write.
        }
    }

    private UserDataStoreException Unavailable(string action, Exception inner) =>
        new(UserDataStoreError.Unavailable, $"Could not {action} '{Path.GetFileName(path)}': {inner.Message}", inner);
}
