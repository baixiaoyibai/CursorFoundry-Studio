"""Build in a clean virtual environment. Never include the working directory as data."""
import os,sys,subprocess,tempfile,zipfile,shutil,importlib.metadata as meta,re
from pathlib import Path
from foundry import ROOT,BUILD_FILES

def check(data):
    for marker in (str(Path.home()),str(ROOT),str(Path.home()).replace(chr(92),'/'),str(ROOT).replace(chr(92),'/')):
        if any(marker.lower().encode(enc) in data.lower() for enc in ('utf-8','utf-16le')):
            raise ValueError('Local build path detected')
    if re.search(rb'(?:sk-[a-zA-Z0-9_-]{24,}|ghp_[a-zA-Z0-9]{28,}|-----BEGIN (?:RSA |EC )?PRIVATE KEY-----)',data):raise ValueError('Credential pattern')

def main():
    assets=[*BUILD_FILES,'tryout.template.html']
    out=ROOT/'deliveries'/'Windows-Review';out.mkdir(exist_ok=True,parents=True)
    with tempfile.TemporaryDirectory(prefix='cf-pkg-') as d:
        work=Path(d);app=work/'dist/CursorFoundry'
        for file in [*assets,'studio.py','foundry.py']:shutil.copyfile(ROOT/file,work/file)
        args=[sys.executable,'-I','-m','PyInstaller','--log-level','WARN','--noupx','--onedir','--windowed','--name','CursorFoundry']
        for file in assets:args+=['--add-data',file+os.pathsep+'.']
        subprocess.run(args+['studio.py'],cwd=work,check=True)
        shutil.copyfile(ROOT/'quickstart.txt',app/'使用说明.txt')
        shutil.copyfile(ROOT/'LICENSE',app/'LICENSE.txt')
        licenses=app/'_internal'/'notices';licenses.mkdir()
        for notice in (Path(sys.base_prefix)/'tcl').glob('*/license.terms'):
            shutil.copyfile(notice,licenses/(notice.parent.name+'-license.terms'))
        shutil.copyfile(Path(sys.base_prefix)/'LICENSE.txt',licenses/'Python.txt')
        for name in ('numpy','pillow','requests','certifi','charset-normalizer','idna','opencv-python-headless','urllib3','pyinstaller','packaging'):
            dist=meta.distribution(name)
            for i,file in enumerate(dist.files or []):
                if '.dist-info/' in str(file) and re.search(r'license|notice|copying',file.name,re.I):
                    shutil.copyfile(dist.locate_file(file),licenses/(name+'-'+str(i)+'-'+file.name))
        tmp=out/'Studio.part'
        with zipfile.ZipFile(tmp,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=5) as z:
            for p in sorted(app.rglob('*')):
                if not p.is_file():continue
                data=p.read_bytes()
                try:check(data)
                except ValueError as e:raise ValueError(str(p.relative_to(app))) from e
                z.writestr(p.relative_to(app.parent).as_posix(),data)
        dest=work/'新用户 Test'
        with zipfile.ZipFile(tmp) as z:
            if z.testzip():raise RuntimeError('ZIP CRC')
            z.extractall(dest);print(len(z.namelist()),'files',flush=True)
        env=dict(os.environ,PATH=os.pathsep.join([os.environ['SystemRoot'],str(Path(os.environ['SystemRoot'])/'System32')]),LOCALAPPDATA=str(dest/'profile'))
        subprocess.run([str(dest/'CursorFoundry/CursorFoundry.exe'),'--self-test'],cwd=dest,env=env,check=True,timeout=180)
        print('PASS portable mode check; no Python, pwsh or Codex in PATH',flush=True)
        tmp.replace(out/'CursorFoundry-Windows-x64.zip')
if __name__=='__main__':main()
