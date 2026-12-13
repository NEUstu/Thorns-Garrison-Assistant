"""Package only our app, local assets, docs, source, and regression fixtures."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import hashlib
import sys
import tempfile

root=Path(__file__).resolve().parents[1]
app="棘刺是一直在C的"
archive=root.parent/(app+"-Windows-x64.zip")
files=[root/n for n in (app+'.exe','build.ps1','使用说明.md','来源与验证.md',
    'docs/images/thorns-original.png',
    'WebView2Loader.dll','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll')]
for folder in ('web','src','tools','vision','assets','credits','data','tests'):
    for path in (root/folder).rglob('*'):
        if not path.is_file() or path.is_symlink() or '__pycache__' in path.parts:continue
        if path.suffix.lower() in {'.dll','.exe','.pyc','.pdb','.log','.tmp'}:continue
        if folder=='tests' and path.suffix.lower() not in {'.cs','.cjs','.py','.md','.js','.png'}:continue
        files.append(path)
with ZipFile(archive,'w',ZIP_DEFLATED,compresslevel=6) as z:
    for f in sorted(files):
        z.write(f,"Thorns/"+f.relative_to(root).as_posix())
with ZipFile(archive,'r') as z:
    assert z.testzip() is None
    assert [name for name in z.namelist() if name.endswith('.exe')]==['Thorns/'+app+'.exe']
    assert len(set(z.namelist()))==len(files)
    assert sum(name.endswith('.dll') for name in z.namelist())==3
    assert not any(n.startswith(('Thorns/extras/', 'Thorns/cache/', 'Thorns/.git/')) for n in z.namelist())
    print(len(files),'files,',archive.stat().st_size,'bytes, sha256',hashlib.sha256(archive.read_bytes()).hexdigest())
    if '--stage' in sys.argv:
        (root/'cache').mkdir(exist_ok=True)
        d=Path(tempfile.mkdtemp(prefix='QA-',dir=str(root/'cache')))
        z.extractall(d)
        print(d.name)
