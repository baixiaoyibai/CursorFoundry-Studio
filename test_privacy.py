import io, os, tempfile, unittest, json
from pathlib import Path
from unittest.mock import patch
from PIL import Image, PngImagePlugin
import foundry as f
import studio

class Privacy(unittest.TestCase):
    def test_cli_custom_service_needs_explicit_match(self):
        with tempfile.TemporaryDirectory() as d,patch.dict(os.environ,{'CURSORFOUNDRY_KEY':'dummy'}),patch.object(f,'build') as build:
            p=Path(d)/'config.json';url='https://example.org/v1'
            p.write_text(json.dumps(dict(provider='api',base=url,model='demo')))
            args=['foundry.py','input.png','--config',str(p)]
            with patch.object(f.sys,'argv',args),self.assertRaisesRegex(ValueError,'--api-base'):f.main()
            build.assert_not_called()
            with patch.object(f.sys,'argv',args+['--api-base',url]):f.main()
            self.assertEqual(build.call_args.args[3],'dummy')

    def test_transparent_data(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/'photo.png'
            im=Image.new('RGBA',(100,80),(123,45,67,0));im.putpixel((3,5),(1,2,3,255))
            info=PngImagePlugin.PngInfo();info.add_text('Author','private-tag');im.save(p,pnginfo=info)
            b=f.reference(p);self.assertNotIn(b'private-tag',b)
            self.assertEqual(Image.open(io.BytesIO(b)).getpixel((0,0)),(0,0,0,0))
    def test_settings(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/'prefs'
            studio.save_options(p,dict(mode='mixed',provider='codex',base='https://example.org/?token=private-tag',model='',key='private-tag'))
            self.assertNotIn('private-tag',p.read_text())
    def test_misplaced_key(self):
        for field,value in [('base','https://example.org/v1/sk-'+'a'*24),('model','sk-'+'a'*24),('base','https://example.org:88888/v1'),('base','https://example.org/v1/images/edits')]:
            with self.subTest(field=field),self.assertRaises(ValueError):f.config(dict({'provider':'api','model':'demo'},**{field:value}))
    def test_clean_environment(self):
        with patch.dict(os.environ,{'PRIVATE_TAG':'marker','CURSORFOUNDRY_KEY':'marker','OPENAI_API_KEY':'marker'}):
            self.assertTrue(hasattr(f,'child_env'))
            self.assertNotIn('marker',f.child_env().values())
    def test_launch(self):
        self.assertNotIn('D:'+chr(92),(f.ROOT/'Studio.cmd').read_text('utf-8'))
    def test_no_pwsh(self):
        import inspect
        self.assertNotIn('pwsh',inspect.getsource(f.package))

    def test_redirect_stops_at_selected_service(self):
        from http.server import HTTPServer,BaseHTTPRequestHandler
        from threading import Thread
        calls=[]
        class Sink(BaseHTTPRequestHandler):
            def log_message(self,*args):pass
            def do_POST(self):
                body=self.rfile.read(int(self.headers['Content-Length']))
                calls.append((self.path,self.headers.get('Authorization'),body))
                self.send_response(307);self.send_header('Location','/other');self.end_headers()
        with HTTPServer(('127.0.0.1',0),Sink) as server:
            t=Thread(target=server.serve_forever,daemon=True);t.start()
            try:
                c=f.config(dict(provider='api',base=f'http://127.0.0.1:{server.server_port}/v1',model='test'))
                with self.assertRaisesRegex(RuntimeError,'307') as error:
                    f.api_draw(f.png(Image.new('RGB',(42,42),'white')),'sample',c,'test-value')
                self.assertEqual(len(calls),1);self.assertEqual(calls[0][:2],('/v1/images/edits','Bearer test-value'))
                self.assertIn(b'filename="reference.png"',calls[0][2]);self.assertNotIn('test-value',str(error.exception))
            finally:server.shutdown();t.join(3)
    def test_proxy_only_in_codex_process(self):
        with patch.dict(os.environ,{'HTTPS_PROXY':'test-proxy','CODEX_HOME':'test-home'}):
            self.assertNotIn('HTTPS_PROXY',f.child_env())
            self.assertNotIn('CODEX_HOME',f.child_env())
            self.assertEqual(f.child_env(network=True)['HTTPS_PROXY'],'test-proxy')
