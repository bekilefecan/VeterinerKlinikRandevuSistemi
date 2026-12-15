import re, html, sqlite3, sys, urllib.request, urllib.parse, http.cookiejar
B='http://localhost:5199'
class NoRedir(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*a,**k): return None
class U:
    def __init__(s): s.o=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()),NoRedir)
    def req(s,path,data=None):
        try:
            r=s.o.open(B+path, urllib.parse.urlencode(data).encode() if data is not None else None); return r.status, r.read().decode()
        except urllib.error.HTTPError as e: return e.code, e.read().decode()
    def post(s,path,tokpath,**d):
        d['__RequestVerificationToken']=re.search(r'__RequestVerificationToken" type="hidden" value="([^"]+)"', s.req(tokpath)[1]).group(1); return s.req(path,d)
def menu(body):
    nav=re.search(r'<ul[^>]*class="navbar-nav me-auto.*?</ul>',body,re.S).group(0)
    return [html.unescape(x.strip()) for x in re.findall(r'<a class="nav-link[^"]*"[^>]*>([^<]+)</a>',nav)]
fail=0
def kontrol(ad,k,ek=''):
    global fail; fail+=not k; print(('GEÇTİ ' if k else 'KALDI ')+ad, '' if k else ek)
anon,uye,adm=U(),U(),U()
uye.post('/Hesap/Kayit','/Hesap/Kayit',Ad='Ayse',Soyad='Test',Email='ayse@test.com',Sifre='abc123',SifreTekrar='abc123')
adm.post('/Hesap/Giris','/Hesap/Giris',Email='B241210081@sakarya.edu.tr',Sifre='sau')
m=menu(anon.req('/')[1]); kontrol('anonim menü',m==['Ana Sayfa'],m)
m=menu(uye.req('/')[1]); kontrol('üye menü',m==['Ana Sayfa','Hayvanlarım','Randevularım','Aşı Takvimi','Asistan Erişimi'],m)
m=menu(adm.req('/')[1]); kontrol('admin menü',m==['Ana Sayfa','Yönetim Paneli','Klinikler','Hizmetler','Veterinerler','Randevu yönetimi'],m)
b=anon.req('/')[1]; kontrol('anonim: Üye ol / Giriş yap',('Üye ol' in html.unescape(b)) and ('Giriş yap' in html.unescape(b)))
b=html.unescape(uye.req('/')[1]); kontrol('üye: rozet + çıkış','>Üye<' in b and 'Çıkış' in b and 'Merhaba, Ayse' in b)
b=html.unescape(adm.req('/')[1]); kontrol('admin rozeti','>Admin<' in b)
kontrol('aktif sayfa vurgusu','nav-link active" href="/Hayvan"' in uye.req('/Hayvan')[1])
kontrol('lang=tr','<html lang="tr">' in anon.req('/')[1])
kontrol('Privacy kaldırıldı', anon.req('/Home/Privacy')[0]==404 and 'Privacy' not in anon.req('/')[1])
kontrol('hero Üye CTA', 'Hayvanlarım' in html.unescape(uye.req('/')[1]))
for yol in ['/','/Hesap/Giris','/Hesap/Kayit']: kontrol('200 '+yol, anon.req(yol)[0]==200)
for yol in ['/Hayvan','/Asi']: kontrol('200 üye '+yol, uye.req(yol)[0]==200)
for yol in ['/Klinik','/Hizmet']: kontrol('200 admin '+yol, adm.req(yol)[0]==200)
kontrol('css sunuluyor', anon.req('/css/site.css')[0]==200 and anon.req('/lib/bootstrap/dist/css/bootstrap.min.css')[0]==200)
c=sqlite3.connect(sys.argv[1]); c.execute("delete from AspNetUserRoles where UserId in (select Id from AspNetUsers where Email like '%@test.com')"); c.execute("delete from AspNetUsers where Email like '%@test.com'"); c.commit()
print('KALAN HATA:',fail)
