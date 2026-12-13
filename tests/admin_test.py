import re, html, sqlite3, sys, time, urllib.request, urllib.parse, http.cookiejar
B='http://localhost:5199'; DB=sys.argv[1]
class NoRedir(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*a,**k): return None
class U:
    def __init__(s): s.yeni()
    def yeni(s): s.o=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()),NoRedir)
    def req(s,path,data=None):
        try:
            r=s.o.open(B+path, urllib.parse.urlencode(data).encode() if data is not None else None); return r.status, html.unescape(r.read().decode()), r.headers.get('Location') or ''
        except urllib.error.HTTPError as e: return e.code, html.unescape(e.read().decode()), e.headers.get('Location') or ''
    def tok(s,path='/'): 
        m=re.search(r'__RequestVerificationToken" type="hidden" value="([^"]+)"', s.req(path)[1]); return m.group(1) if m else ''
    def post(s,path,tokpath='/',**d):
        d['__RequestVerificationToken']=s.tok(tokpath); return s.req(path,d)
    def giris(s,mail,sifre): s.yeni(); return s.post('/Hesap/Giris','/Hesap/Giris',Email=mail,Sifre=sifre)
def q(sql): c=sqlite3.connect(DB); r=c.execute(sql).fetchall(); c.commit(); c.close(); return r
def uid(mail): return q(f"select Id from AspNetUsers where Email='{mail}'")[0][0]
def roller(mail): return sorted(r for (r,) in q(f"select r.Name from AspNetUserRoles ur join AspNetRoles r on r.Id=ur.RoleId join AspNetUsers u on u.Id=ur.UserId where u.Email='{mail}'"))
def sayi(body,etiket): return int(re.search(re.escape(etiket)+r'</div>\s*<div[^>]*>(\d+)',body).group(1))
fail=0
def kontrol(ad,k,ek=''):
    global fail; fail+=not k; print(('GEÇTİ ' if k else 'KALDI ')+ad, '' if k else ek)

anon,a,b,adm=U(),U(),U(),U()
a.post('/Hesap/Kayit','/Hesap/Kayit',Ad='Ayse',Soyad='Test',Email='ayse@test.com',Sifre='abc123',SifreTekrar='abc123')
b.post('/Hesap/Kayit','/Hesap/Kayit',Ad='Mehmet',Soyad='Test',Email='mehmet@test.com',Sifre='abc123',SifreTekrar='abc123')
for ad,tur in (('Pamuk','Kedi'),('Boncuk','Kedi'),('Karabas','Köpek')):
    a.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad=ad,Tur=tur,DogumTarihi='2022-01-01',Kilo='4')
adm.giris('B241210081@sakarya.edu.tr','sau')
A,Bid,X=uid('ayse@test.com'),uid('mehmet@test.com'),uid('B241210081@sakarya.edu.tr')

kontrol('anonim → giriş', 'Hesap/Giris' in anon.req('/Admin')[2])
kontrol('üye → erişim engeli', 'ErisimEngellendi' in a.req('/Admin')[2] and 'ErisimEngellendi' in a.req('/Admin/Kullanicilar')[2])
s,body,_=adm.req('/Admin'); kontrol('admin dashboard 200', s==200)
DIGER_UYE=q("select count(*) from AspNetUserRoles ur join AspNetRoles r on r.Id=ur.RoleId join AspNetUsers u on u.Id=ur.UserId where r.Name='Uye' and u.Email not like '%@test.com'")[0][0]
DIGER=q("select count(*) from AspNetUsers where Email not like '%@test.com' and Email<>'B241210081@sakarya.edu.tr'")[0][0]
kontrol('üye sayısı 2 (+ test dışı hesaplar)', sayi(body,'Üye (hayvan sahibi)')==2+DIGER_UYE, sayi(body,'Üye (hayvan sahibi)'))
kontrol('admin sayısı 1', sayi(body,'>Admin')==1 if False else sayi(body,'<div class="text-muted small">Admin')==1)
kontrol('hayvan sayısı 3', sayi(body,'Kayıtlı hayvan')==3)
kontrol('tür dağılımı Kedi 2 / Köpek 1', re.search(r'Kedi</div>.*?>2</div>',body,re.S) is not None and re.search(r'Köpek</div>.*?>1</div>',body,re.S) is not None)
kontrol('navbar Yönetim Paneli (admin)', 'Yönetim Paneli' in body and 'Yönetim Paneli' not in a.req('/')[1])

body=adm.req('/Admin/Kullanicilar')[1]; kontrol('liste 3 kullanıcı (+ test dışı hesaplar)', body.count('<tr>')-1==3+DIGER, body.count('<tr>')-1)
kontrol('kendi satırında buton yok', re.search(r'Siz</span>.*?</tr>',body,re.S).group(0).count('<button')==0)
body=adm.req('/Admin/Kullanicilar?arama=ayse')[1]; kontrol('arama', 'ayse@test.com' in body and 'mehmet@test.com' not in body)
body=adm.req('/Admin/Kullanicilar?rol=Admin')[1]; kontrol('rol süzgeci', 'B241210081' in body and 'ayse@test.com' not in body)
body=adm.req('/Admin/Kullanicilar?rol=Uydurma')[1]; kontrol('geçersiz rol yok sayılır', 'ayse@test.com' in body)

kontrol('üye POST AdminYap engellenir', 'ErisimEngellendi' in a.post(f'/Admin/AdminYap/{Bid}','/Hayvan')[2] and roller('mehmet@test.com')==['Uye'])
kontrol('tokensız POST reddedilir', adm.req(f'/Admin/AdminYap/{Bid}',{})[0]==400 and roller('mehmet@test.com')==['Uye'])
kontrol('olmayan id 404', adm.post('/Admin/AdminYap/yok','/Admin/Kullanicilar')[0]==404)

r=adm.post(f'/Admin/AdminYap/{A}','/Admin/Kullanicilar',donus='/Admin/Kullanicilar?arama=ayse')
kontrol('admin yap + aynı süzgece dönüş', roller('ayse@test.com')==['Admin','Uye'] and r[2]=='/Admin/Kullanicilar?arama=ayse', (roller('ayse@test.com'),r[2]))
kontrol('dış adrese dönüş engellenir', adm.post(f'/Admin/AdminYap/{A}','/Admin/Kullanicilar',donus='https://kotu-site.com')[2]=='/Admin/Kullanicilar')
a.giris('ayse@test.com','abc123'); kontrol('yeni admin paneli açar', a.req('/Admin')[0]==200)
r=adm.post(f'/Admin/AdminligiKaldir/{X}','/Admin/Kullanicilar'); kontrol('kendi yetkisini alamaz', roller('B241210081@sakarya.edu.tr')==['Admin'] and 'Kendi Admin' in adm.req(r[2])[1])
adm.post(f'/Admin/AdminligiKaldir/{A}','/Admin/Kullanicilar'); kontrol('yetki alınır', roller('ayse@test.com')==['Uye'])

r=adm.post(f'/Admin/Kilitle/{X}','/Admin/Kullanicilar'); kontrol('kendini kilitleyemez', 'kilitleyemezsiniz' in adm.req(r[2])[1] and q(f"select LockoutEnd from AspNetUsers where Id='{X}'")[0][0] is None)
b.giris('mehmet@test.com','abc123'); kontrol('B oturum açık', b.req('/Hayvan')[0]==200)
adm.post(f'/Admin/Kilitle/{Bid}','/Admin/Kullanicilar')
kontrol('kilitli rozet', 'Kilitli' in adm.req('/Admin/Kullanicilar?arama=mehmet')[1] and sayi(adm.req('/Admin')[1],'Kilitli hesap')==1)
yeni=U(); yeni.giris('mehmet@test.com','abc123'); kontrol('kilitli hesap giriş yapamaz', yeni.req('/Hayvan')[0]!=200 and 'Çok fazla' in yeni.post('/Hesap/Giris','/Hesap/Giris',Email='mehmet@test.com',Sifre='abc123')[1])
print('... açık oturumun düşmesi için 65 sn bekleniyor'); time.sleep(65)
kontrol('kilitli B açık oturumu düştü', 'Hesap/Giris' in b.req('/Hayvan')[2], b.req('/Hayvan')[:1])
adm.post(f'/Admin/KilidiAc/{Bid}','/Admin/Kullanicilar'); b.giris('mehmet@test.com','abc123'); kontrol('kilit açılınca giriş yapar', b.req('/Hayvan')[0]==200)

q("delete from Hayvanlar where SahipId in (select Id from AspNetUsers where Email like '%@test.com')")
q("delete from AspNetUserRoles where UserId in (select Id from AspNetUsers where Email like '%@test.com')")
q("delete from AspNetUsers where Email like '%@test.com'")
print('KALAN HATA:',fail)
