"""Pack a built mod folder into a release zip: mkzip.py <mod_dir> <out.zip>."""
import os
import sys
import zipfile


def main() -> int:
    src, out = sys.argv[1], sys.argv[2]
    root = os.path.dirname(os.path.abspath(src))
    if os.path.exists(out):
        os.remove(out)
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
        for base, _, files in os.walk(src):
            for name in sorted(files):
                if name.upper() == "MANIFEST.TXT":
                    continue  # build artifact, not shipped
                full = os.path.join(base, name)
                z.write(full, os.path.relpath(full, root))
    print("zip ->", out, os.path.getsize(out), "bytes,", len(zipfile.ZipFile(out).namelist()), "files")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
