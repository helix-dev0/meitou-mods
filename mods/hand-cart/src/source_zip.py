"""Writes assets/LICENSE and assets/source.zip, which tools/package.sh ships with the mod (the AGPL's source)."""
import pathlib
import shutil
import sys
import zipfile

mod = pathlib.Path(__file__).resolve().parent.parent
licence = pathlib.Path(sys.argv[1])

files = [mod / name for name in ("meitou.json", "README.md", "HandCart.mod")]
files += [f for pattern in ("*.cs", "*.csproj", "*.py") for f in (mod / "src").glob(pattern)]
files += [f for f in (mod / "art").rglob("*")
          if f.suffix in (".py", ".cs", ".csproj", ".json", ".txt") and not {"bin", "obj"} & set(f.parts)]

(mod / "assets").mkdir(exist_ok=True)
shutil.copyfile(licence, mod / "assets" / "LICENSE")
with zipfile.ZipFile(mod / "assets" / "source.zip", "w", zipfile.ZIP_DEFLATED) as out:
    for f in sorted(files):
        out.write(f, f.relative_to(mod).as_posix())
    out.write(licence, "LICENSE")
    # The build's Meitou version and folder.
    out.write(mod.parent.parent / "Directory.Build.props", "Directory.Build.props")
