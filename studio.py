"""Native producer window. Never stores API keys and never executes the customer EXEs."""
import contextlib, json, os, queue, threading, tkinter as tk
from tkinter import ttk, filedialog, messagebox
from pathlib import Path
from PIL import Image, ImageTk
import foundry as f

PREF=f.JOBS/'studio.json'
MODES={'全动态':'animated','部分动态':'mixed','全静态':'static'}
SOURCES={'Codex · ChatGPT 订阅':'codex','OpenAI 兼容 · 图生图 API':'api'}

def load_options(path):
    c={'mode':'mixed',**f.config({})}
    try:
        obj=json.loads(path.read_text('utf-8'))
        if obj.get('mode') in f.MODES:c['mode']=obj['mode']
        if obj.get('attempts') in (1,2):c['attempts']=int(obj['attempts'])
        if obj.get('provider')=='api':c.update(provider='api',base='')
    except (OSError,ValueError,TypeError,AttributeError):pass
    return c

def save_options(path,c):
    safe=f.config(c)
    f.record(path,{k:safe[k] for k in ('provider','mode','attempts') if k in safe})

class Output:
    def __init__(self,q):self.q=q
    def write(self,t):
        if t.strip():self.q.put(('msg',t.strip()))
        return len(t)
    def flush(self):pass

class Studio:
    def __init__(self,root,pref=PREF):
        self.root=root;self.pref=pref;self.q=queue.Queue();self.path=None;self.busy=False;self.result=None
        c=load_options(pref);root.title('CursorFoundry  /  指针工坊  v0.1.0-beta.1');root.configure(bg='#f5f4ee');root.minsize(740,530)
        root.protocol('WM_DELETE_WINDOW',self.close);root.columnconfigure(0,weight=1);root.rowconfigure(1,weight=1)
        style=ttk.Style(root);style.theme_use('clam');style.configure('.',font=('Microsoft YaHei UI',10),background='#f5f4ee',foreground='#162039')
        style.configure('TButton',padding=(12,9));style.configure('Main.TButton',background='#126457',foreground='white',font=('Microsoft YaHei UI',11,'bold'))
        style.map('Main.TButton',background=[('disabled','#9caea9'),('active','#084f44')]);style.configure('TCombobox',padding=6);style.configure('TEntry',padding=6)
        bar=tk.Frame(root,bg='#162039');bar.grid(row=0,sticky='ew');tk.Label(bar,text='CursorFoundry    /    指针工坊',font=('Microsoft YaHei UI',15,'bold'),bg='#162039',fg='#fffaee').pack(side='left',padx=22,pady=14)
        tk.Label(bar,text='WINDOWS    32  ·  48  ·  64 px',font=('Consolas',10),fg='#9bdfcc',bg='#162039').pack(side='right',padx=22)
        body=ttk.Frame(root,padding=22);body.grid(row=1,sticky='nsew');body.columnconfigure(1,weight=1);body.rowconfigure(0,weight=1)
        controls=ttk.Frame(body);controls.grid(row=0,column=0,sticky='nsew',padx=(0,24));controls.columnconfigure(0,weight=1)
        self.inputs=[]
        def row(parent,label,var,values=None,secret=False):
            ttk.Label(parent,text=label).pack(anchor='w',pady=(7,3))
            if values:widget=ttk.Combobox(parent,textvariable=var,values=list(values),state='readonly',width=30)
            else:widget=ttk.Entry(parent,textvariable=var,show='●' if secret else '')
            widget.pack(fill='x');self.inputs.append(widget);return widget
        self.provider=tk.StringVar(value=next(k for k,v in SOURCES.items() if v==c['provider']))
        self.mode=tk.StringVar(value=next(k for k,v in MODES.items() if v==c['mode']))
        self.model=tk.StringVar(value=c['model']);self.base=tk.StringVar(value=c['base']);self.key=tk.StringVar();self.retry=tk.BooleanVar(value=c['attempts']>1)
        row(controls,'生图方式',self.provider,SOURCES).bind('<<ComboboxSelected>>',self.toggle)
        self.api=ttk.Frame(controls);row(self.api,'接口地址（含 /v1）',self.base);row(self.api,'API Key · 仅本次，官方地址可用环境变量',self.key,secret=True)
        self.rest=ttk.Frame(controls);self.rest.pack(fill='x');row(self.rest,'模型名 · Codex 可留空',self.model)
        ttk.Label(self.rest,text='制作模式').pack(anchor='w',pady=(10,4))
        choices=ttk.Frame(self.rest);choices.pack(fill='x')
        for label in MODES:
            button=ttk.Radiobutton(choices,text=label,value=label,variable=self.mode,command=self.cost)
            button.pack(side='left',expand=True,anchor='w',padx=(0,6));self.inputs.append(button)
        chk=ttk.Checkbutton(self.rest,text='构图不合格时，每组自动重画一次',variable=self.retry,command=self.cost);chk.pack(anchor='w',pady=(12,0));self.inputs.append(chk)
        self.hint=ttk.Label(self.rest,foreground='#48645c',wraplength=286,justify='left');self.hint.pack(anchor='w',pady=(8,0));self.toggle()
        right=ttk.Frame(body);right.grid(row=0,column=1,sticky='nsew');right.columnconfigure(0,weight=1);right.rowconfigure(0,weight=1)
        self.viewer=tk.Label(right,text='选择一张参考图\n\nPNG  /  JPG  /  WebP  /  BMP',bg='#e5eae6',fg='#476159',width=36,height=12,font=('Microsoft YaHei UI',11));self.viewer.grid(row=0,column=0,sticky='nsew')
        self.filename=ttk.Label(right,text='未选择文件');self.filename.grid(row=1,column=0,pady=(7,10),sticky='w')
        self.pick=ttk.Button(right,text='选择参考图…',command=self.choose);self.pick.grid(row=2,column=0,sticky='ew')
        self.go=ttk.Button(right,text='开始制作',style='Main.TButton',command=self.start,state='disabled');self.go.grid(row=3,column=0,sticky='ew',pady=(8,0))
        self.progress=ttk.Progressbar(root,mode='indeterminate');self.progress.grid(row=2,column=0,sticky='ew',padx=22)
        self.log=tk.Text(root,height=4,wrap='word',font=('Microsoft YaHei UI',9),bg='#f5f4ee',fg='#334c59',relief='flat',state='disabled');self.log.grid(row=3,sticky='ew',padx=22,pady=8)
        footer=ttk.Frame(root,padding=(22,0,22,16));footer.grid(row=4,sticky='ew');self.openbtn=ttk.Button(footer,text='打开成品文件夹',command=lambda:os.startfile(self.result),state='disabled');self.openbtn.pack(side='right')
        self.preview=ttk.Button(footer,text='预览成品',command=lambda:os.startfile(self.result.parent/'tryout.html'),state='disabled');self.preview.pack(side='right',padx=6)
        ttk.Button(footer,text='使用说明',command=self.help).pack(side='left')
        ttk.Button(footer,text='打开任务目录',command=self.open_jobs).pack(side='left',padx=6)
        self.info('开始后会把参考图发送到所选服务。只制作文件，不会更换当前指针。');root.after(90,self.poll)
    def help(self):
        messagebox.showinfo('如何制作', '① Codex：先安装官方 CLI 并用 ChatGPT 登录，模型名可空。\nAPI：填服务地址（例如 https://api.openai.com/v1）、图生图模型及密钥。需支持 images/edits 和 b64_json。\n② 选模式、参考图，确认可以上传到所选服务，再点开始。\n③ 完成后只分享成品文件夹里的两个 EXE 或任务里的 CursorFoundry.zip。卸载恢复系统默认。\n\n任务目录含私人素材和缓存，请勿分享。关闭后不保存密钥、接口地址或模型名。')
    def open_jobs(self):
        try:
            f.JOBS.mkdir(parents=True,exist_ok=True);os.startfile(f.JOBS)
        except OSError:messagebox.showerror('打开失败','请检查本机用户目录写入权限')
    def toggle(self,event=None):
        if event:self.model.set('')
        if SOURCES[self.provider.get()]=='api':self.api.pack(before=self.rest,fill='x')
        else:self.api.pack_forget();self.key.set('')
        self.cost()
    def cost(self,event=None):
        mode=MODES[self.mode.get()]
        moving=sum(f.dynamic(role,mode) for role in f.ROLES)
        split=f'{moving} 动态 / {len(f.ROLES)-moving} 静态'
        if mode=='mixed':split+='（后台工作、忙碌）'
        n=len(f.groups(mode));billing='API 可能按次收费' if SOURCES[self.provider.get()]=='api' else '使用订阅额度，不转计费 API'
        self.hint.config(text=f'{split}\n首次生成 {n} 组，最多 {n*(1+int(self.retry.get()))} 次请求。\n{billing}。')
    def info(self,text):
        self.log.configure(state='normal');self.log.insert('end',text+'\n');self.log.see('end');self.log.configure(state='disabled')
    def choose(self):
        s=filedialog.askopenfilename(filetypes=[('参考图','*.png *.jpg *.jpeg *.webp *.bmp')]);
        if s:self.set_image(Path(s))
    def set_image(self,path):
        try:
            import io
            im=Image.open(io.BytesIO(f.reference(path)));im.thumbnail((370,235));self.icon=ImageTk.PhotoImage(im)
        except Exception:
            self.path=None;self.viewer.configure(image='',text='请选择有效图片',width=36,height=12);self.filename.configure(text='未选择文件');self.go.configure(state='disabled')
            messagebox.showerror('图片无效','请选择可读取的 PNG、JPG、WebP 或 BMP（最短边至少 24 像素，最多 2500 万像素）。');return
        self.path=path;self.filename.configure(text=path.name[:42]);self.viewer.configure(image=self.icon,text='',width=350,height=236);self.go.configure(state='normal')
        self.preview.configure(state='disabled');self.openbtn.configure(state='disabled')
    def start(self):
        if self.busy or not self.path:return
        opts=dict(provider=SOURCES[self.provider.get()],model=self.model.get().strip(),mode=MODES[self.mode.get()],base=self.base.get().strip(),attempts=2 if self.retry.get() else 1)
        key=''
        try:
            f.check_local();opts=f.config(opts)
            if opts['provider']=='api':
                target=opts['base'].rstrip('/')
                key=self.key.get().strip()
                if not key and target=='https://api.openai.com/v1':key=os.environ.get('CURSORFOUNDRY_KEY','')
                if not key:raise ValueError('请在 API Key 栏填写密钥。自定义地址不会自动读取环境密钥。')
                if key in target or key in opts['model']:raise ValueError('请从地址和模型名中移除密钥')
                if not messagebox.askokcancel('确认发送给此服务',f'参考图和密钥将发送到：\n{target}/images/edits\n请核对地址，接口可能收费。',default='cancel'):return
            else:f.codex_cmd()
            save_options(self.pref,opts)
        except (ValueError,RuntimeError,OSError) as exc:messagebox.showerror('检查配置',str(exc));return
        self.key.set('')
        self.info('本次制作：'+self.mode.get()+' · '+self.hint.cget('text').splitlines()[0])
        self.busy=True;self.result=None;self.progress.start(12)
        for w in self.inputs+[self.go,self.pick,self.preview,self.openbtn]:w.configure(state='disabled')
        def work():
            try:
                with contextlib.redirect_stdout(Output(self.q)):result=f.build(self.path,opts['mode'],opts,key)
                self.q.put(('ok',result))
            except Exception as exc:self.q.put(('err',str(exc)))
        threading.Thread(target=work,daemon=False).start()
    def poll(self):
        while not self.q.empty():
            kind,value=self.q.get()
            if kind=='msg':self.info(value);continue
            self.busy=False;self.progress.stop()
            for w in self.inputs+[self.go,self.pick]:w.configure(state='readonly' if isinstance(w,ttk.Combobox) else 'normal')
            if kind=='err':self.info('停止：'+value);continue
            self.result=value;self.openbtn.configure(state='normal');self.preview.configure(state='normal')
            with Image.open(value.parent/'preview.png') as im:
                im.thumbnail((345,230));self.icon=ImageTk.PhotoImage(im);self.viewer.configure(image=self.icon)
            self.filename.configure(text=self.mode.get()+' · 校验通过 · 成品在 release 文件夹')
        self.root.after(90,self.poll)
    def close(self):
        if self.busy:self.info('任务仍在进行，完成后再关闭。');return
        self.root.destroy()

def self_test():
    # Local packaging smoke test: never contact a provider or launch either installer.
    import tempfile
    from PIL import ImageDraw
    root=tk.Tk();root.withdraw()
    try:
        with tempfile.TemporaryDirectory(prefix='CF 本地 ') as d:
            path=Path(d);app=Studio(root,path/'prefs.json');root.update_idletasks();f.check_local()
            for name,mode in MODES.items():
                app.mode.set(name);app.cost();job=path/mode
                art={}
                for role in f.ROLES:
                    art[role]=[]
                    for k in range(4 if f.dynamic(role,mode) else 1):
                        im=Image.new('RGBA',(100,100),'black');draw=ImageDraw.Draw(im)
                        draw.rectangle((12,12,87,87),'white');draw.rectangle((23+k*7,32,42+k*7,56),'black');art[role].append(im)
                hot=f.render(art,mode,job/'frames');release=f.package(job,mode,hot)
                if set(p.name for p in release.iterdir())!=set(f.EXES):raise RuntimeError('成品清单不匹配')
                report=json.loads((job/'native.json').read_text('utf-8'))
                if len(report)!=17 or sum(row['frames']>1 for row in report.values())!={'mixed':2,'static':0,'animated':17}[mode]:raise RuntimeError('模式数量不匹配')
                if f.sys.stdout:print(mode,'OK',flush=True)
    finally:root.destroy()

if __name__=='__main__':
    if f.sys.argv[1:]==['--self-test']:
        try:self_test()
        except Exception:
            if f.sys.stderr:raise
            raise SystemExit(1)
    else:
        root=tk.Tk();app=Studio(root);root.mainloop()