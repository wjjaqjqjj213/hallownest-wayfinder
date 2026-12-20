#!/usr/bin/env python3
"""F-REL-1 release artifact check: no machine-specific absolute paths.

Reads the PE debug directory (CodeView/RSDS) structurally, scans the DLL and
PDB for local absolute path prefixes, and verifies the Publish.zip layout.
Usage: python scripts/verify_release_paths.py <publish_dir> [forbidden_prefix...]
"""
import re
import struct
import sys
import zipfile
from pathlib import Path


def rsds_paths(data: bytes):
    pe_off = struct.unpack_from("<I", data, 0x3C)[0]
    if data[pe_off:pe_off + 4] != b"PE\0\0":
        raise ValueError("not a PE file")
    coff = pe_off + 4
    num_sections = struct.unpack_from("<H", data, coff + 2)[0]
    opt_size = struct.unpack_from("<H", data, coff + 16)[0]
    opt = coff + 20
    magic = struct.unpack_from("<H", data, opt)[0]
    dd = opt + (96 if magic == 0x10B else 112)
    debug_rva, debug_size = struct.unpack_from("<II", data, dd + 8 * 6)
    if debug_size == 0:
        return []
    sec = opt + opt_size
    sections = []
    for i in range(num_sections):
        base = sec + i * 40
        vsize, vaddr, rsize, rptr = struct.unpack_from("<IIII", data, base + 8)
        sections.append((vaddr, max(vsize, rsize), rptr))

    def rva_to_off(rva):
        for vaddr, size, rptr in sections:
            if vaddr <= rva < vaddr + size:
                return rptr + (rva - vaddr)
        raise ValueError("RVA not mapped: 0x%x" % rva)

    out = []
    off = rva_to_off(debug_rva)
    for i in range(debug_size // 28):
        base = off + i * 28
        typ, size, _rva, ptr = struct.unpack_from("<IIII", data, base + 12)
        if typ == 2 and size > 24:  # IMAGE_DEBUG_TYPE_CODEVIEW
            blob = data[ptr:ptr + size]
            if blob[:4] == b"RSDS":
                raw = blob[24:].split(b"\0", 1)[0]
                out.append(raw.decode("utf-8", "replace"))
    return out


def main():
    pub = Path(sys.argv[1])
    prefixes = [p.encode("utf-8") for p in sys.argv[2:]] or [b"WorkBuddyWorkspace", b"D://", b"C://"]
    failures = []
    zpath = pub / "Publish.zip"
    with zipfile.ZipFile(zpath) as z:
        names = [i.filename for i in z.infolist()]
        if names != ["HallownestWayfinder.dll", "HallownestWayfinder.pdb"]:
            failures.append("unexpected zip entries: %s" % names)
        for name in names:
            data = z.read(name)
            if name.endswith(".dll"):
                for p in rsds_paths(data):
                    if re.match(r"^[A-Za-z]:[\\/]", p):
                        failures.append("RSDS absolute path: %s" % p)
                    elif p.startswith("//") or p.startswith("\\\\"):
                        failures.append("RSDS UNC path: %s" % p)
                    print("RSDS:", p)
            for pref in prefixes:
                if pref in data:
                    failures.append("%s contains forbidden prefix %r" % (name, pref))
    if failures:
        print("FAIL")
        for f in failures:
            print(" -", f)
        sys.exit(1)
    print("PASS: zip entries, RSDS path and local-path scan clean (%s)" % pub)


if __name__ == "__main__":
    main()
