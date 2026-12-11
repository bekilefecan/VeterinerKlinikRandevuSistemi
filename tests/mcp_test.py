import re, html, json, sqlite3, sys, urllib.request, urllib.parse, http.cookiejar
from datetime import date, timedelta
B='http://localhost:5199'; DB=sys.argv[1]
class NoRedir(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*a,**k): return None
class U:
    def __init__(s): s.o=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()),NoRedir)
    def req(s,path,data=None):
        try:
            r=s.o.open(B+path, urllib.parse.urlencode(data).encode() if data is not None else None); return r.status, html.unescape(r.read().decode()), r.headers.get('Location') or ''
        except urllib.error.HTTPError as e: return e.code, html.unescape(e.read().decode()), e.headers.get('Location') or ''
    def post(s,path,tokpath='/',**d):
        d['__RequestVerificationToken']=re.search(r'__RequestVerificationToken" type="hidden" value="([^"]+)"', s.req(tokpath)[1]).group(1); return s.req(path,d)
    def anahtar(s):
        body=s.post('/Hesap/McpAnahtariOlustur','/Hesap/McpAnahtari')[1]
        m=re.search(r'id="mcpAnahtar"[^>]*value="(vk_[0-9a-f]+)"',body); return m.group(1) if m else None
def mcp(anahtar, method, params=None, opener=None, idn=[0]):
    idn[0]+=1
    istek=urllib.request.Request(B+'/mcp', json.dumps({'jsonrpc':'2.0','id':idn[0],'method':method,'params':params or {}}).encode(),
        {'Content-Type':'application/json','Accept':'application/json, text/event-stream','MCP-Protocol-Version':'2025-11-25'})
    if anahtar: istek.add_header('Authorization','Bearer '+anahtar)
    try: r=(opener or urllib.request.build_opener()).open(istek); govde=r.read().decode(); durum=r.status
    except urllib.error.HTTPError as e: return e.code, None
    veri=[l[5:].strip() for l in govde.splitlines() if l.startswith('data:')]
    return durum, json.loads(veri[-1] if veri else govde)
def init(k): return mcp(k,'initialize',{'protocolVersion':'2025-11-25','capabilities':{},'clientInfo':{'name':'test','version':'1'}})
def arac(k,ad,**args):
    d,j=mcp(k,'tools/call',{'name':ad,'arguments':args}); r=j['result']
    metin=''.join(c.get('text','') for c in r.get('content',[]))
    return r.get('isError',False), metin
def q(sql): c=sqlite3.connect(DB); r=c.execute(sql).fetchall(); c.commit(); c.close(); return r
fail=0
def kontrol(ad,k,ek=''):
    global fail; fail+=not k; print(('GEÇTİ ' if k else 'KALDI ')+ad, '' if k else ek)
d=lambda n:(date.today()+timedelta(days=n)).isoformat()

a,b,adm=U(),U(),U()
a.post('/Hesap/Kayit','/Hesap/Kayit',Ad='Ayse',Soyad='Test',Email='ayse@test.com',Sifre='abc123',SifreTekrar='abc123')
b.post('/Hesap/Kayit','/Hesap/Kayit',Ad='Mehmet',Soyad='Test',Email='mehmet@test.com',Sifre='abc123',SifreTekrar='abc123')
adm.post('/Hesap/Giris','/Hesap/Giris',Email='B241210081@sakarya.edu.tr',Sifre='sau')
a.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Pamuk',Tur='Kedi',Irk='Van',DogumTarihi=d(-800),Kilo='4.2')
b.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Karabas',Tur='Köpek',DogumTarihi=d(-800),Kilo='20')
pid=q("select Id from Hayvanlar where Ad='Pamuk'")[0][0]; e=f'/Asi/Ekle?hayvanId={pid}'
a.post(e,e,AsiAdi='Kuduz',YapilmaTarihi=d(-360),SonrakiDozTarihi=d(5))

print('-- Web sayfası')
kontrol('anahtar sayfası üye 200', a.req('/Hesap/McpAnahtari')[0]==200)
kontrol('admin anahtar sayfasına giremez', 'ErisimEngellendi' in adm.req('/Hesap/McpAnahtari')[2])
kontrol('navbar Asistan Erişimi', 'Asistan Erişimi' in a.req('/')[1])
kA=a.anahtar(); kB=b.anahtar()
kontrol('anahtar oluşturuldu ve bir kez gösterildi', kA and kA not in a.req('/Hesap/McpAnahtari')[1])
kontrol('veritabanında anahtarın kendisi yok, özeti var', q(f"select count(*) from AspNetUserTokens where Value='{kA}'")==[(0,)] and q("select count(*) from AspNetUserTokens where LoginProvider='McpErisim'")==[(2,)])

print('-- Yetkilendirme')
kontrol('anahtarsız → 401', init(None)[0]==401)
kontrol('yanlış anahtar → 401', init('vk_'+'0'*64)[0]==401)
cerezli=a.o; kontrol('tarayıcı çereziyle → 401 (çerez geçmez)', mcp(None,'initialize',{'protocolVersion':'2025-11-25','capabilities':{},'clientInfo':{'name':'t','version':'1'}},opener=cerezli)[0]==401)
durum,j=init(kA); kontrol('geçerli anahtar initialize 200', durum==200 and 'result' in j, j)

print('-- Araçlar')
d_,j=mcp(kA,'tools/list'); adlar=sorted(t['name'] for t in j['result']['tools'])
kontrol('5 araç listeleniyor', adlar==['asi_kaydi_ekle','asi_takvimi','hayvanlarim','randevu_olustur','uygun_saatler'], adlar)
hata,m=arac(kA,'hayvanlarim'); kontrol('hayvanlarim sadece kendi hayvanı', not hata and 'Pamuk' in m and 'Karabas' not in m, m)
hata,m=arac(kA,'asi_takvimi',hayvanAdi='pamuk'); j=json.loads(m)
kontrol('asi_takvimi (küçük harf) bekleyen + geçmiş', not hata and j['bekleyenDozlar'][0]['asi']=='Kuduz' and '5 gün kaldı' in j['bekleyenDozlar'][0]['durum'] and len(j['gecmisAsilar'])==1, m)
hata,m=arac(kA,'asi_takvimi',hayvanAdi='Karabas'); kontrol('başkasının hayvanı bulunamaz', hata and 'Karabas' not in m.split('Hayvanlarınız')[1] if 'Hayvanlarınız' in m else hata, m)
hata,m=arac(kB,'asi_takvimi',hayvanAdi='Pamuk'); kontrol('B anahtarıyla Pamuk görünmez', hata and 'Kuduz' not in m, m)

print('-- Veri yazan araç (kurallar MVC ile aynı servis)')
hata,m=arac(kA,'asi_kaydi_ekle',hayvanAdi='Pamuk',asiAdi='Karma',yapilmaTarihi=d(-10),sonrakiDozTarihi=d(355))
kontrol('geçerli kayıt eklenir', not hata and q("select count(*) from AsiKayitlari where AsiAdi='Karma' and HayvanId=%d"%pid)==[(1,)], m)
hata,m=arac(kA,'asi_kaydi_ekle',hayvanAdi='Pamuk',asiAdi='Lösemi',yapilmaTarihi=d(3)); kontrol('gelecek tarih reddedilir (servis kuralı)', hata and 'gelecekte olamaz' in m, m)
hata,m=arac(kA,'asi_kaydi_ekle',hayvanAdi='Pamuk',asiAdi='Lösemi',yapilmaTarihi=d(-2000)); kontrol('doğumdan önce reddedilir', hata and 'doğum' in m, m)
hata,m=arac(kA,'asi_kaydi_ekle',hayvanAdi='Pamuk',asiAdi='Lösemi',yapilmaTarihi='15.03.2026'); kontrol('yanlış tarih biçimi', hata and 'yyyy-MM-dd' in m, m)
hata,m=arac(kA,'asi_kaydi_ekle',hayvanAdi='Pamuk',asiAdi='X',yapilmaTarihi=d(-1)); kontrol('kısa aşı adı reddedilir', hata and '2-100' in m, m)
hata,m=arac(kB,'asi_kaydi_ekle',hayvanAdi='Pamuk',asiAdi='Sahte',yapilmaTarihi=d(-1)); kontrol('B, A hayvanına yazamaz', hata and q("select count(*) from AsiKayitlari where AsiAdi='Sahte'")==[(0,)], m)
kontrol('eklenen aşı web sayfasında görünür', 'Karma' in a.req(f'/Hayvan/Detay/{pid}')[1])

print('-- Anahtar yaşam döngüsü')
kA2=a.anahtar(); kontrol('yeni anahtar eskisini geçersiz kılar', init(kA)[0]==401 and init(kA2)[0]==200)
a.post('/Hesap/McpAnahtariIptal','/Hesap/McpAnahtari'); kontrol('iptal edilen anahtar → 401', init(kA2)[0]==401)
bid=q("select Id from AspNetUsers where Email='mehmet@test.com'")[0][0]
adm.post(f'/Admin/Kilitle/{bid}','/') if False else q(f"update AspNetUsers set LockoutEnd='9999-12-31 23:59:59+00:00' where Id='{bid}'")
kontrol('kilitli hesabın anahtarı → 401', init(kB)[0]==401)

for t in ("delete from AsiKayitlari where HayvanId in (select h.Id from Hayvanlar h join AspNetUsers u on u.Id=h.SahipId where u.Email like '%@test.com')",
          "delete from Hayvanlar where SahipId in (select Id from AspNetUsers where Email like '%@test.com')",
          "delete from AspNetUserTokens where UserId in (select Id from AspNetUsers where Email like '%@test.com')",
          "delete from AspNetUserRoles where UserId in (select Id from AspNetUsers where Email like '%@test.com')",
          "delete from AspNetUsers where Email like '%@test.com'"): q(t)
print('KALAN HATA:',fail)
