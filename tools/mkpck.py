"""Build a Godot 4 (format version 3) .pck from a directory.

Layout reproduced from the game's own mod packs (roka.pck / Kaguya.pck), which this writer verifies
against: a 32-byte header, file data starting at byte 128, then the directory, then 8 zero bytes and a
trailing GDPC magic so the engine can find the pack from the end of the file.

Entry paths are root-relative (no "res://" prefix), which is what the pack flag PACK_REL_FILEBASE
(0x2) expects: the pack is mounted at res://.

usage: python mkpck.py <source dir> <out.pck>
"""

import hashlib
import os
import struct
import sys

MAGIC = b"GDPC"
PACK_FORMAT_VERSION = 3
VERSION_MAJOR = 4
VERSION_MINOR = 5
VERSION_PATCH = 1
PACK_REL_FILEBASE = 0x2
DATA_START = 128


def collect(root):
    entries = []
    for base, _dirs, names in os.walk(root):
        for name in sorted(names):
            full = os.path.join(base, name)
            rel = os.path.relpath(full, root).replace("\\", "/")
            entries.append((rel, full))
    entries.sort(key=lambda item: item[0])
    return entries


def pad_path(path):
    """Index path strings are padded with NUL bytes to a 4-byte multiple, exactly as Godot's PCKPacker does."""
    raw = path.encode("utf-8")
    if len(raw) % 4:
        raw += b"\x00" * (4 - len(raw) % 4)
    return raw


def build(root, out_path):
    files = collect(root)
    data = bytearray()
    index = bytearray()
    base_offset = DATA_START

    for rel, full in files:
        with open(full, "rb") as handle:
            content = handle.read()
        # With PACK_REL_FILEBASE the engine reads every payload at (file_base + offset), so offsets are
        # stored relative to the start of the data region.
        offset = len(data)
        data += content
        path = pad_path(rel)
        index += struct.pack("<I", len(path))
        index += path
        index += struct.pack("<QQ", offset, len(content))
        index += hashlib.md5(content).digest()
        index += struct.pack("<I", 0)

    dir_offset = base_offset + len(data)

    out = bytearray()
    out += MAGIC
    out += struct.pack("<I", PACK_FORMAT_VERSION)
    out += struct.pack("<I", VERSION_MAJOR)
    out += struct.pack("<I", VERSION_MINOR)
    out += struct.pack("<I", VERSION_PATCH)
    out += struct.pack("<I", PACK_REL_FILEBASE)
    out += struct.pack("<Q", base_offset)
    out += struct.pack("<Q", dir_offset)
    out += b"\x00" * (DATA_START - len(out))
    assert len(out) == DATA_START
    out += data
    out += struct.pack("<I", len(files))
    out += index
    out += b"\x00" * 8
    out += MAGIC

    with open(out_path, "wb") as handle:
        handle.write(bytes(out))

    print("packed %d files -> %s (%d bytes)" % (len(files), out_path, len(out)))
    return len(files)


def verify(pck_path):
    """Read the pack back and check every entry against the file system."""
    with open(pck_path, "rb") as handle:
        blob = handle.read()
    assert blob[:4] == MAGIC, "missing magic"
    version, major, minor, patch, flags = struct.unpack_from("<5I", blob, 4)
    base, dir_offset = struct.unpack_from("<QQ", blob, 24)
    assert (version, major, minor, patch) == (3, 4, 5, 1), (version, major, minor, patch)
    assert flags == PACK_REL_FILEBASE, flags
    count = struct.unpack_from("<I", blob, dir_offset)[0]
    off = dir_offset + 4
    total = 0
    for _ in range(count):
        (length,) = struct.unpack_from("<I", blob, off)
        off += 4
        name = blob[off:off + length].decode("utf-8").rstrip("\x00")
        off += length
        offset, size = struct.unpack_from("<QQ", blob, off)
        off += 16
        digest = blob[off:off + 16]
        off += 16
        (entry_flags,) = struct.unpack_from("<I", blob, off)
        off += 4
        payload = blob[base + offset:base + offset + size]
        assert len(payload) == size, name
        assert hashlib.md5(payload).digest() == digest, name
        assert entry_flags == 0, name
        total += size
    assert blob[-4:] == MAGIC, "missing trailing magic"
    print("verified %d entries, %d payload bytes, dir ends at %d, file %d" % (count, total, off, len(blob)))
    return count


if __name__ == "__main__":
    if len(sys.argv) != 3:
        print(__doc__)
        raise SystemExit(2)
    build(sys.argv[1], sys.argv[2])
    verify(sys.argv[2])
