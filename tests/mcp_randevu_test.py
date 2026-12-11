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
import datetime as dt
d=lambda n:(date.today()+timedelta(days=n)).isoformat()
TEMIZ=("delete from Randevular where VeterinerId in (select Id from Veterinerler where KlinikId in (select Id from Klinikler where Ad like 'TestKlinik%'))",
 "delete from Klinikler where Ad like 'TestKlinik%'",
 "delete from Veterinerler where KullaniciId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AsiKayitlari where HayvanId in (select h.Id from Hayvanlar h join AspNetUsers u on u.Id=h.SahipId where u.Email like '%@test.com')",
 "delete from Hayvanlar where SahipId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AspNetUserTokens where UserId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AspNetUserRoles where UserId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AspNetUsers where Email like '%@test.com'")
for t in TEMIZ: q(t)
a,b=U(),U()
a.post('/Hesap/Kayit','/Hesap/Kayit',Ad='Ayse',Soyad='Test',Email='ayse@test.com',Sifre='abc123',SifreTekrar='abc123')
b.post('/Hesap/Kayit','/Hesap/Kayit',Ad='Mehmet',Soyad='Test',Email='mehmet@test.com',Sifre='abc123',SifreTekrar='abc123')
U().post('/Hesap/Kayit','/Hesap/Kayit',Ad='Dr. Zeynep',Soyad='Hekim',Email='hekim@test.com',Sifre='abc123',SifreTekrar='abc123')
a.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Pamuk',Tur='Kedi',Irk='Van',DogumTarihi=d(-800),Kilo='4.2')
b.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Karabas',Tur='Köpek',DogumTarihi=d(-800),Kilo='20')
pid=q("select Id from Hayvanlar where Ad='Pamuk'")[0][0]
# Klinik 09:00-17:00, Muayene 30 dk 250 TL, hekimin o gün 09:00-12:00 mesaisi
gun=date.today()+timedelta(days=2); gunNo=(gun.weekday()+1)%7  # DayOfWeek: Pazar=0
q("insert into Klinikler(Ad,AcilisSaati,KapanisSaati) values('TestKlinik','09:00:00','17:00:00')")
kid=q("select Id from Klinikler where Ad='TestKlinik'")[0][0]
q(f"insert into Hizmetler(Ad,SureDakika,Ucret,KlinikId) values('Muayene',30,'250.0',{kid})")
hid=q(f"select Id from Hizmetler where KlinikId={kid}")[0][0]
q(f"insert into Veterinerler(KullaniciId,KlinikId) select Id,{kid} from AspNetUsers where Email='hekim@test.com'")
vid=q(f"select Id from Veterinerler where KlinikId={kid}")[0][0]
q(f"insert into VeterinerHizmetler(VeterinerId,HizmetId) values({vid},{hid})")
q(f"insert into Musaitlikler(VeterinerId,Gun,BaslangicSaati,BitisSaati) values({vid},{gunNo},'09:00:00','12:00:00')")
kA=a.anahtar(); kB=b.anahtar()
G=gun.isoformat()
print('-- Araç listesi')
adlar=sorted(t['name'] for t in mcp(kA,'tools/list')[1]['result']['tools'])
kontrol('5 araç listeleniyor', adlar==['asi_kaydi_ekle','asi_takvimi','hayvanlarim','randevu_olustur','uygun_saatler'], adlar)
print('-- uygun_saatler')
hata,m=arac(kA,'uygun_saatler',hizmetAdi='MUAYENE',tarih=G); j=json.loads(m) if not hata else {}
kontrol('büyük harfle bulunur, hekim ve aralık döner', not hata and j['hekimler'][0]['veteriner']=='Dr. Zeynep Hekim' and j['hekimler'][0]['uygunAraliklar'][0]=={'ilkBaslangic':G+' 09:00','sonBaslangic':G+' 11:30'}, m)
kontrol('süre ve ücret döner', not hata and j['sureDakika']==30 and j['ucretTl']==250 and j['klinik']=='TestKlinik', m)
hata,m=arac(kA,'uygun_saatler',hizmetAdi='Ameliyat',tarih=G); kontrol('olmayan hizmet → hata, hizmet listesi', hata and 'Muayene' in m, m)
hata,m=arac(kA,'uygun_saatler',hizmetAdi='Muayene',tarih='12.12.2026'); kontrol('yanlış tarih biçimi', hata and 'yyyy-MM-dd' in m, m)
hata,m=arac(kA,'uygun_saatler',hizmetAdi='Muayene',tarih=d(-1)); kontrol('geçmiş gün → uygun saat yok', not hata and json.loads(m)['uygunHekimSayisi']==0, m)
gunSonra=(gun+timedelta(days=1)).isoformat()
hata,m=arac(kA,'uygun_saatler',hizmetAdi='Muayene',tarih=gunSonra); kontrol('mesaisiz gün → uygun saat yok', not hata and json.loads(m)['uygunHekimSayisi']==0, m)

print('-- randevu_olustur')
hata,m=arac(kA,'randevu_olustur',hayvanAdi='pamuk',hizmetId=hid,veterinerId=vid,baslangic=G+' 10:00')
kontrol('geçerli randevu oluşur', not hata and q(f"select count(*) from Randevular where HayvanId={pid} and VeterinerId={vid}")==[(1,)], m)
satir=q(f"select SureDakika,Ucret,Durum,Baslangic,Bitis from Randevular where HayvanId={pid}")[0]
kontrol('süre, ücret, durum kaydedildi', satir[0]==30 and float(satir[1])==250 and satir[2]==0 and satir[3].startswith(G+' 10:00') and satir[4].startswith(G+' 10:30'), satir)
hata,m=arac(kA,'uygun_saatler',hizmetAdi='Muayene',tarih=G); al=json.loads(m)['hekimler'][0]['uygunAraliklar']
kontrol('dolu saat uygun listesinden çıkar (iki aralık)', [x['sonBaslangic'][-5:] for x in al]==['09:30','11:30'] and al[1]['ilkBaslangic'].endswith('10:30'), m)
hata,m=arac(kB,'randevu_olustur',hayvanAdi='Karabas',hizmetId=hid,veterinerId=vid,baslangic=G+' 10:15'); kontrol('çakışan saat reddedilir', hata and 'çakış' in m, m)
hata,m=arac(kB,'randevu_olustur',hayvanAdi='Karabas',hizmetId=hid,veterinerId=vid,baslangic=G+' 13:00'); kontrol('mesai dışı reddedilir', hata and 'çalışma saatleri' in m, m)
hata,m=arac(kB,'randevu_olustur',hayvanAdi='Karabas',hizmetId=hid,veterinerId=vid,baslangic=d(-1)+' 10:00'); kontrol('geçmiş saat reddedilir', hata and 'Gelecekte' in m, m)
hata,m=arac(kB,'randevu_olustur',hayvanAdi='Karabas',hizmetId=hid,veterinerId=vid,baslangic=G+'T10:45'); kontrol('yanlış saat biçimi', hata and 'yyyy-MM-dd HH:mm' in m, m)
hata,m=arac(kB,'randevu_olustur',hayvanAdi='Karabas',hizmetId=hid,veterinerId=99999,baslangic=G+' 11:00'); kontrol('olmayan hekim reddedilir', hata, m)
hata,m=arac(kB,'randevu_olustur',hayvanAdi='Pamuk',hizmetId=hid,veterinerId=vid,baslangic=G+' 11:00')
kontrol('B, A\'nın hayvanına randevu alamaz', hata and 'Pamuk' not in m.split('Hayvanlarınız')[-1] and q("select count(*) from Randevular")[0][0]==1, m)
hata,m=arac(kB,'randevu_olustur',hayvanAdi='Karabas',hizmetId=hid,veterinerId=vid,baslangic=G+' 10:30'); kontrol('hemen ardındaki saat alınabilir', not hata, m)
kontrol('toplam 2 randevu, hiçbiri başka sahibe yazılmadı', q("select count(*) from Randevular")==[(2,)] and q(f"select count(*) from Randevular where HayvanId={pid}")==[(1,)])
hata,m=arac(kB,'hayvanlarim'); kontrol('B hâlâ yalnız kendi hayvanını görür', 'Pamuk' not in m, m)
print('-- Yetki')
kontrol('anahtarsız randevu aracı → 401', mcp(None,'tools/call',{'name':'randevu_olustur','arguments':{}})[0]==401)

for t in TEMIZ: q(t)
print('KALAN HATA:',fail)
