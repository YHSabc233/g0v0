// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using System.IO.Compression;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// A single file belonging to an entry of an installation, along with the means to read it.
    /// </summary>
    /// <remarks>
    /// Skins and beatmaps of an osu!stable installation may be stored as archives, so the contents of an entry cannot
    /// always be described by a path on disk.
    /// </remarks>
    public class ManageFile
    {
        /// <summary>
        /// The name the file has within the entry (and therefore the name it should be written with).
        /// </summary>
        public string Filename { get; init; } = string.Empty;

        public long Size { get; init; }

        /// <summary>
        /// Opens a readable stream over the file's contents.
        /// </summary>
        public Func<Stream> Open { get; init; } = () => Stream.Null;

        /// <summary>
        /// Creates a file backed by a file on disk.
        /// </summary>
        public static ManageFile FromPath(string filename, string fullPath, long? size = null)
        {
            long length = 0;

            try
            {
                length = new FileInfo(fullPath).Length;
            }
            catch (Exception)
            {
                // A file which cannot be stat'ed is reported as empty; copying it will surface the real error.
            }

            return new ManageFile
            {
                Filename = filename,
                Size = size ?? length,
                Open = () => System.IO.File.Open(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read),
            };
        }

        /// <summary>
        /// Creates a file backed by an entry of a zip-based archive.
        /// </summary>
        public static ManageFile FromArchive(string filename, string archivePath, long size)
        {
            return new ManageFile
            {
                Filename = filename,
                Size = size,
                Open = () =>
                {
                    ZipArchive archive = ZipFile.OpenRead(archivePath);
                    ZipArchiveEntry? entry = archive.GetEntry(filename);

                    try
                    {
                        if (entry == null)
                            throw new IOException(@"The file is no longer present in the archive.");

                        return new OwnershipStream(archive, entry.Open());
                    }
                    catch
                    {
                        archive.Dispose();
                        throw;
                    }
                },
            };
        }

        private class OwnershipStream : Stream
        {
            private readonly IDisposable owner;
            private readonly Stream inner;

            public OwnershipStream(IDisposable owner, Stream inner)
            {
                this.owner = owner;
                this.inner = inner;
            }

            public override bool CanRead => inner.CanRead;

            public override bool CanSeek => inner.CanSeek;

            public override bool CanWrite => false;

            public override long Length => inner.Length;

            public override long Position
            {
                get => inner.Position;
                set => inner.Position = value;
            }

            public override void Flush() => inner.Flush();

            public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);

            public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    inner.Dispose();
                    owner.Dispose();
                }

                base.Dispose(disposing);
            }
        }
    }
}
