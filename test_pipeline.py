import unittest, tempfile, os, sys, json, shutil, subprocess
from pathlib import Path
from PIL import Image,ImageDraw
from collections import Counter

ROOT=Path(__file__).resolve().parent
class PipelineTests(unittest.TestCase):
    def test_provider(self):
        import foundry as f
        self.assertIn('3 columns',f.prompt(*f.groups('mixed')[0]))
        with self.assertRaises(ValueError):f.config({'provider':'garbage'})
        with self.assertRaises(ValueError):f.config({'provider':'api','model':'a','base':'http://example.org/v1'})
        with self.assertRaises(ValueError):f.config({'provider':'api','model':'a','base':'https://user:pw@example.org'})
        with self.assertRaises(ValueError):f.config({'provider':'codex','model':'--disable=stuff'})
        self.assertEqual(f.config({})['provider'],'codex')
        ref=f.png(Image.new('RGB',(512,512),'red'))
        self.assertTrue(ref.startswith(b'\x89PNG'))
        with self.assertRaises(ValueError): f.valid_sheet(ref,ref)
        with self.assertRaises(ValueError): f.valid_sheet(b'not an image',ref)
    def test_plan(self):
        import foundry as f
        for mode,expected in [('static',17),('mixed',23),('animated',68)]:
            plan=f.groups(mode)
            cells=[s for _,_,items in plan for s in items]
            self.assertEqual(len(set(cells)),expected)
            self.assertEqual(Counter(n for n,k in cells),{n:(4 if f.dynamic(n,mode) else 1) for n in f.ROLES})
            self.assertTrue(all(w*h==len(items) for w,h,items in plan))
            self.assertLessEqual(len(plan),{'static':3,'mixed':3,'animated':9}[mode])
    def test_cache(self):
        import foundry as f
        with tempfile.TemporaryDirectory() as d:
            path=Path(d); calls=[]
            def draw():
                calls.append(1);return Image.new('RGB',(640,640),'blue')
            a=f.cached(path,'abc',draw); b=f.cached(path,'abc',draw)
            self.assertEqual(a,b);self.assertEqual(len(calls),1)
            a.write_bytes(b'damaged'); f.cached(path,'abc',draw)
            self.assertEqual(len(calls),2)
            self.assertNotEqual(a,f.cached(path,'xyz',draw))

    def test_cutout(self):
        import foundry as f
        im=Image.new('RGB',(512,256),'lime');d=ImageDraw.Draw(im)
        for x in [128,384]:
            d.ellipse((x-80,50,x+80,210),'orange','black',9)
            d.ellipse((x-22,108,x+22,153),'#006655')
        tiles=f.split_sheet(im,2,1)
        self.assertEqual(len(tiles),2)
        for t in tiles:
            self.assertEqual(t.getpixel((0,0))[3],0)
            self.assertGreater(t.getpixel((t.width//2,t.height//2))[3],200)
        with self.assertRaises(ValueError):f.split_sheet(Image.new('RGB',im.size,'lime'),2,1)
        with self.assertRaises(ValueError):f.split_sheet(im,3,1)
        self.assertEqual(len(f.split_sheet(t,1,1)),1)

    def test_batch_contract(self):
        import foundry as f
        with tempfile.TemporaryDirectory() as d:
            c=f.config({'provider':'api','model':'example'})
            with self.assertRaisesRegex(RuntimeError,'密钥'):
                f.produce(b'test',c,'mixed',Path(d),Path(d)/'cache','')
            self.assertFalse((Path(d)/'release').exists())
            self.assertEqual(f.source_key(b'a','text',c),f.source_key(b'a','text',dict(c,attempts=3)))
            self.assertNotEqual(f.source_key(b'a','text',c),f.source_key(b'b','text',c))

    def test_render(self):
        import foundry as f
        with tempfile.TemporaryDirectory() as d:
            art={}
            for n in f.ROLES:
                art[n]=[]
                for j in range(4):
                    im=Image.new('RGBA',(90,90));dr=ImageDraw.Draw(im)
                    dr.polygon([(2,2),(52,20),(85,85),(30,76)],'white','black',5);dr.ellipse((36+j*3,40,50+j*3,52),'red');art[n].append(im)
            out=Path(d);f.render(art,'animated',out)
            self.assertEqual(len(list(out.glob('*.png'))),136)
            with Image.open(out/'Arrow-0.png') as im:
                self.assertEqual(im.size,(256,256));self.assertGreater(im.getpixel((32,32))[3],100)
            art.pop('Person');self.assertRaises(ValueError,f.render,art,'animated',out)

    def test_strict(self):
        import foundry as f
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)
            for file in ['make.ps1','Forge.cs','Pack.cs']:shutil.copy2(ROOT/file,p/file)
            (p/'frames').mkdir()
            (p/'frames/hotspots.txt').write_text(''.join(f'{n} 8 8\n' for n in f.ROLES))
            def start():return subprocess.run(['pwsh','-NoProfile','-File','make.ps1','-Mode','static','-Strict','-Import','frames'],cwd=p,capture_output=True)
            fail=start();self.assertNotEqual(fail.returncode,0);self.assertIn(b'missing:Arrow',fail.stderr)
            im=Image.new('RGBA',(128,128));dr=ImageDraw.Draw(im);dr.rectangle((18,18,96,96),'white','black',8)
            for n in f.ROLES:im.save(p/'frames'/f'{n}-0.png')
            ok=start();self.assertEqual(ok.returncode,0,ok.stderr)
            data=(p/'draft/static/Arrow.cur').read_bytes()
            self.assertEqual(data[10:14],b'\x08\x00\x08\x00')

    def test_hand_tip(self):
        import foundry as f
        tile=Image.new('RGBA',(150,150));dr=ImageDraw.Draw(tile)
        dr.rectangle((18,2,23,9),'black');dr.rectangle((15,26,39,104),'black');dr.rectangle((15,86,120,145),'black')
        x,y=f.anchor('Hand',tile);self.assertTrue(25<=y<=32 and 15<=x<=39,(x,y))

    def test_shipping_guard(self):
        import foundry as f
        with tempfile.TemporaryDirectory() as d:
            path=Path(d)
            with self.assertRaises(ValueError): f.verify_inputs(path,'mixed')
            with self.assertRaises(ValueError): f.verify_package(path/'bad.zip',path)
            with self.assertRaises(ValueError):f.verify_native(b'broken',False)

    def test_connected_decoration(self):
        import foundry as f
        t=Image.new('RGBA',(150,150));d=ImageDraw.Draw(t)
        d.rectangle((15,26,39,104),'black');d.rectangle((15,86,120,145),'black')
        d.rectangle((19,1,23,26),'white');d.rectangle((19,1,23,10),'black')
        x,y=f.anchor('Hand',t);self.assertTrue(24<=y<=32,(x,y))

    def test_entry(self):
        import foundry as f
        with tempfile.TemporaryDirectory() as d:
            root=Path(d);ref=root/'试验.png';Image.new('RGB',(768,768),'yellow').save(ref)
            with self.assertRaisesRegex(RuntimeError,'密钥'):
                f.build(ref,'mixed',{'provider':'api','model':'test'},'',root)
            self.assertFalse(list(root.glob('*/release')))
            with self.assertRaises(ValueError):f.build(ref,'typo',{},'',root)
            with self.assertRaises(RuntimeError):f.check_events([{'type':'turn.completed'}])

    def test_studio(self):
        import studio
        with tempfile.TemporaryDirectory() as d:
            file=Path(d)/'prefs.json'
            studio.save_options(file,{'provider':'codex','mode':'mixed','model':'','base':'https://api.openai.com/v1','key':'never-persist'})
            self.assertNotIn('never-persist',file.read_text())
            self.assertEqual(studio.load_options(file)['mode'],'mixed')
            file.write_text('{}');self.assertEqual(studio.load_options(file)['provider'],'codex')

    def test_preview(self):
        import foundry as f
        with tempfile.TemporaryDirectory() as d:
            t=Image.new('RGBA',(64,64),'red');frames={n:[{k:t.resize((k,k)) for k in (32,48,64)}] for n in f.ROLES}
            f.tryout(Path(d),frames,{n:(5,6) for n in f.ROLES})
            s=(Path(d)/'tryout.html').read_text('utf-8');self.assertIn('data:image/png;base64,',s);self.assertNotIn('https://',s);self.assertIn('Arrow',s)

    def test_compact_release(self):
        import foundry as f
        with tempfile.TemporaryDirectory() as d:
            base=Path(d)
            for n in (*f.BUILD_FILES,'make.ps1'):shutil.copy2(ROOT/n,base/n)
            r=subprocess.run(['pwsh','-NoProfile','-File','make.ps1','-Mode','mixed','-Auto','-Test'],cwd=base,capture_output=True)
            self.assertEqual(r.returncode,0,(r.stdout,r.stderr));folder=base/'build/mixed'
            f.verify_package(next((base/'dist').glob('*.zip')),folder)
            self.assertLess((folder/f.EXES[1]).stat().st_size,65536)
            self.assertIn(b'PASS compact',r.stdout)
            for name in f.EXES:
                self.assertIn((ROOT/'LICENSE').read_bytes(),(folder/name).read_bytes())

    def test_reject_invalid_cache(self):
        import foundry as f
        with tempfile.TemporaryDirectory() as d:
            root=Path(d);p=root/'cache';c=f.config({'provider':'api','model':'demo','attempts':1})
            key=f.source_key(b'test',f.prompt(*f.groups('mixed')[0]),c)
            bad=f.cached(p,key,lambda:Image.new('RGB',(650,650),'lime'))
            with self.assertRaisesRegex(ValueError,'第 1 组'):
                f.produce(b'test',c,'mixed',root/'run',p,'dummy')
            self.assertFalse(bad.exists())
            self.assertTrue((root/'run/rejected-1-0.png').is_file())

    def test_user_mode_controls(self):
        import studio
        import tkinter as tk
        from tkinter import ttk
        root=tk.Tk();root.withdraw()
        try:
            with tempfile.TemporaryDirectory() as d:
                pref=Path(d)/'studio.json'
                app=studio.Studio(root,pref);root.update_idletasks()
                controls=[w for w in app.inputs if isinstance(w,ttk.Radiobutton)]
                self.assertEqual({str(w['text']) for w in controls},{'全动态','部分动态','全静态'})
                self.assertEqual(studio.MODES[app.mode.get()],'mixed')
                for w in controls:
                    w.invoke();root.update_idletasks()
                    self.assertEqual(sum(x.instate(['selected']) for x in controls),1)
                    actual=studio.MODES[app.mode.get()]
                    mode,count={'全动态':('animated',17),'部分动态':('mixed',2),'全静态':('static',0)}[str(w['text'])]
                    self.assertEqual(mode,actual)
                    self.assertIn(f'{count} 动态',app.hint.cget('text'))
                    self.assertIn(f'{17-count} 静态',app.hint.cget('text'))
                    studio.save_options(pref,dict(mode=actual,provider='codex'))
                    self.assertEqual(studio.load_options(pref)['mode'],mode)
        finally:root.destroy()