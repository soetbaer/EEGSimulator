import ssl,sys,hashlib,http.server,threading,os,base64
d=os.path.dirname(os.path.abspath(__file__)); cfg=os.path.join(d,'scenario')
def exe(tag): 
    b=b'MZ'+tag.encode()+b'\0'*1200000; return b
GOOD=open(sys.argv[1],'rb').read(); EVIL=open(sys.argv[2],'rb').read(); OLD=exe('ALTE-VERSION')
h=lambda b:(hashlib.sha256(b).hexdigest()+'  NeuroSim.exe\n').encode()
sig=lambda n:open(os.path.join(d,n),'rb').read() if os.path.exists(os.path.join(d,n)) else None
R='/soetbaer/EEGSimulator/releases'
class H(http.server.BaseHTTPRequestHandler):
    def log_message(s,*a): open(os.path.join(d,'log'),'a').write(s.headers.get('Host','')+' '+s.path+'\n')
    def out(s,b,code=200,loc=None):
        s.send_response(code)
        if loc: s.send_header('Location',loc)
        s.send_header('Content-Length',str(len(b or b''))); s.end_headers(); s.wfile.write(b or b'')
    def do_GET(s):
        sc=open(cfg).read().strip(); p=s.path
        if p==R+'/latest':
            t={'fremdes-repo':'https://github.com/angreifer/EEGSimulator/releases/tag/9.9.9','fremder-host':'https://evil.test'+R+'/tag/9.9.9','pfadtrick':'https://github.com'+R+'/tag/9.9.9%2F..%2F..%2Fx'}.get(sc,'https://github.com'+R+'/tag/9.9.9')
            return s.out(b'',302,t)
        if 'api.github.com' in s.headers.get('Host',''): return s.out(b'[]')
        good=sc in('echt',); body=GOOD
        if sc in('exe-getauscht','beides-getauscht','umleitung-https','umleitung-http','fremder-schluessel'): body=EVIL
        if sc=='alte-exe-als-neu': body=OLD
        if p.endswith('.sha256'):
            if sc=='ohne-pruefsumme': return s.out(b'',404)
            if sc=='pruefsumme-endlos':
                s.send_response(200); s.end_headers()
                n=0
                try:
                    while n<300_000_000: s.wfile.write(b'a'*1_000_000); n+=1_000_000
                except Exception: pass
                open(os.path.join(d,'log'),'a').write('endlos gesendet MB %d\n'%(n//1000000)); return
            return s.out(h(GOOD if sc=='exe-getauscht' else body))
        if p.endswith('.sig'):
            f={'alte-exe-als-neu':'alt.sig','fremder-schluessel':'fremd.sig','ohne-signatur':None}.get(sc,'echt.sig')
            b=sig(f) if f else None
            return s.out(b,200 if b else 404)
        if p.startswith('/cdn'): return s.out(EVIL)
        if p.endswith('NeuroSim.exe'):
            if sc=='umleitung-https': return s.out(b'',302,'https://evil.test/cdn')
            if sc=='umleitung-http': return s.out(b'',302,'http://evil.test:8080/cdn')
            if sc=='abgeschnitten': return s.out(body[:1100000])
            return s.out(body)
        s.out(b'',404)
S=http.server.ThreadingHTTPServer; S.allow_reuse_address=True
a=S(('127.0.0.1',443),H); c=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); c.load_cert_chain(os.path.join(d,'srv.pem'),os.path.join(d,'srv.key')); a.socket=c.wrap_socket(a.socket,server_side=True)
b=S(('127.0.0.1',8080),H); threading.Thread(target=b.serve_forever,daemon=True).start(); a.serve_forever()
