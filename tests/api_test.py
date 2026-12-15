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
import json
d=lambda n:(date.today()+timedelta(days=n)).isoformat()
TEMIZ=("delete from Randevular where HayvanId in (select h.Id from Hayvanlar h join AspNetUsers u on u.Id=h.SahipId where u.Email like '%@test.com')",
 "delete from Klinikler where Ad like 'TestKlinik%'",
 "delete from Veterinerler where KullaniciId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AsiKayitlari where HayvanId in (select h.Id from Hayvanlar h join AspNetUsers u on u.Id=h.SahipId where u.Email like '%@test.com')",
 "delete from Hayvanlar where SahipId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AspNetUserTokens where UserId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AspNetUserRoles where UserId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AspNetUsers where Email like '%@test.com'")
for t in TEMIZ: q(t)
def kayit(ad,mail):
    u=U(); u.post('/Hesap/Kayit','/Hesap/Kayit',Ad=ad,Soyad='Test',Email=mail,Sifre='abc123',SifreTekrar='abc123'); return u
a,b,anon,adm=kayit('Ayse','ayse@test.com'),kayit('Mehmet','mehmet@test.com'),U(),U()
adm.post('/Hesap/Giris','/Hesap/Giris',Email='B241210081@sakarya.edu.tr',Sifre='sau')
kayit('Dr. Zeynep','hekim@test.com')
a.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Pamuk',Tur='Kedi',DogumTarihi=d(-800),Kilo='4')
b.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Max',Tur='Köpek',DogumTarihi=d(-800),Kilo='9')
pA=q("select Id from Hayvanlar where Ad='Pamuk'")[0][0]; pB=q("select Id from Hayvanlar where Ad='Max'")[0][0]
gun=date.today()+timedelta(days=2); gunNo=(gun.weekday()+1)%7; G=gun.isoformat()
q("insert into Klinikler(Ad,AcilisSaati,KapanisSaati) values('TestKlinik','09:00:00','17:00:00')")
kid=q("select Id from Klinikler where Ad='TestKlinik'")[0][0]
q(f"insert into Hizmetler(Ad,SureDakika,Ucret,KlinikId) values('Muayene',30,'250.0',{kid})"); hz=q(f"select Id from Hizmetler where KlinikId={kid}")[0][0]
q(f"insert into Veterinerler(KullaniciId,KlinikId) select Id,{kid} from AspNetUsers where Email='hekim@test.com'"); vid=q(f"select Id from Veterinerler where KlinikId={kid}")[0][0]
q(f"insert into VeterinerHizmetler(VeterinerId,HizmetId) values({vid},{hz})")
q(f"insert into Musaitlikler(VeterinerId,Gun,BaslangicSaati,BitisSaati) values({vid},{gunNo},'09:00:00','12:00:00')")

def api(u,metot,yol,govde=None,token=True):
    h={'Content-Type':'application/json','Accept':'application/json'}
    if token and u is not None and metot!='GET':
        h['RequestVerificationToken']=re.search(r'__RequestVerificationToken" type="hidden" value="([^"]+)"', u.req('/')[1]).group(1)
    r=urllib.request.Request(B+yol,json.dumps(govde).encode() if govde is not None else None,h,method=metot)
    o=(u.o if u is not None else urllib.request.build_opener(NoRedir))
    try: x=o.open(r); return x.status,x.read().decode(),dict(x.headers)
    except urllib.error.HTTPError as e: return e.code,e.read().decode(),dict(e.headers)
gov=lambda **k: {'asiAdi':'Kuduz','yapilmaTarihi':d(-5),**k}

print('-- Oturum ve rol')
kontrol('oturumsuz GET /api/veterinerler → 401', api(None,'GET','/api/veterinerler')[0]==401)
kontrol('oturumsuz GET aşılar → 401', api(None,'GET',f'/api/hayvanlar/{pA}/asilar')[0]==401)
kontrol('oturumsuz POST aşı → 401 (yönlendirme yok)', api(None,'POST',f'/api/hayvanlar/{pA}/asilar',gov(),token=False)[0]==401)
r=api(adm,'GET',f'/api/hayvanlar/{pA}/asilar'); kontrol('admin (Üye değil) aşı ucuna giremez → 403', r[0]==403, r[0])
print('-- Hekim listesi ve uygun saatler')
s,g,_=api(a,'GET','/api/veterinerler'); j=json.loads(g) if s==200 else []
kontrol('GET /api/veterinerler → 200, hekim ve hizmeti içerir', s==200 and any(x['adSoyad']=='Dr. Zeynep Test' and x['hizmetler'] and x['hizmetler'][0]['ad']=='Muayene' for x in j), g[:200])
kontrol('klinikId filtresi çalışır', len(json.loads(api(a,'GET',f'/api/veterinerler?klinikId={kid}')[1]))==1 and json.loads(api(a,'GET','/api/veterinerler?klinikId=99999')[1])==[])
kontrol('klinikId=0 → 400', api(a,'GET','/api/veterinerler?klinikId=0')[0]==400)
s,g,_=api(a,'GET',f'/api/veterinerler/uygun?hizmetId={hz}&tarih={G}'); j=json.loads(g) if s==200 else []
kontrol('uygun hekim ve saat aralığı → 200', s==200 and len(j)==1 and j[0]['saatler'][0]['ilkBaslangic']=='09:00:00' and j[0]['saatler'][0]['sonBaslangic']=='11:30:00', g[:200])
kontrol('parametre eksik → 400', api(a,'GET','/api/veterinerler/uygun')[0]==400 and api(a,'GET',f'/api/veterinerler/uygun?hizmetId={hz}')[0]==400)
kontrol('geçmiş tarih → 400', api(a,'GET',f'/api/veterinerler/uygun?hizmetId={hz}&tarih={d(-1)}')[0]==400)
kontrol('olmayan hizmet → 404', api(a,'GET',f'/api/veterinerler/uygun?hizmetId=99999&tarih={G}')[0]==404)
kontrol('mesaisiz gün → 200 ve boş liste', json.loads(api(a,'GET',f'/api/veterinerler/uygun?hizmetId={hz}&tarih={(gun+timedelta(days=1)).isoformat()}')[1])==[])
print('-- Aşı kayıtları: sahiplik')
s,g,_=api(a,'GET',f'/api/hayvanlar/{pA}/asilar'); kontrol('kendi hayvanının aşı takvimi → 200', s==200 and json.loads(g)=={'gecmis':[],'bekleyenDozlar':[]}, g)
kontrol('başkasının hayvanı → 404', api(b,'GET',f'/api/hayvanlar/{pA}/asilar')[0]==404)
kontrol('olmayan hayvan → 404', api(a,'GET','/api/hayvanlar/99999/asilar')[0]==404)
print('-- Aşı ekleme (POST)')
s,g,h=api(a,'POST',f'/api/hayvanlar/{pA}/asilar',gov(sonrakiDozTarihi=d(360)))
yeni=json.loads(g).get('id') if s==201 else None
kontrol('geçerli kayıt → 201 + Location', s==201 and yeni and f'/api/hayvanlar/{pA}/asilar/{yeni}' in h.get('Location',''), (s,h.get('Location'),g[:150]))
kontrol('kayıt veritabanına yazıldı', q(f"select count(*) from AsiKayitlari where HayvanId={pA} and AsiAdi='Kuduz'")==[(1,)])
kontrol('Location adresindeki kayıt → 200', api(a,'GET',f'/api/hayvanlar/{pA}/asilar/{yeni}')[0]==200)
kontrol('başkası aynı aşı kaydını göremez → 404', api(b,'GET',f'/api/hayvanlar/{pA}/asilar/{yeni}')[0]==404)
kontrol('aşı id doğru ama hayvan id yanlış → 404', api(b,'GET',f'/api/hayvanlar/{pB}/asilar/{yeni}')[0]==404 and api(a,'GET',f'/api/hayvanlar/{pB}/asilar/{yeni}')[0]==404)
s,g,_=api(a,'GET',f'/api/hayvanlar/{pA}/asilar'); j=json.loads(g)
kontrol('takvimde geçmiş ve bekleyen doz görünür', len(j['gecmis'])==1 and len(j['bekleyenDozlar'])==1, g[:200])
kontrol('antiforgery token olmadan POST → 400, kayıt yok', api(a,'POST',f'/api/hayvanlar/{pA}/asilar',gov(asiAdi='Tokensiz'),token=False)[0]==400 and q("select count(*) from AsiKayitlari where AsiAdi='Tokensiz'")==[(0,)])
kontrol('kısa aşı adı → 400', api(a,'POST',f'/api/hayvanlar/{pA}/asilar',gov(asiAdi='K'))[0]==400)
kontrol('gelecek tarih → 400', api(a,'POST',f'/api/hayvanlar/{pA}/asilar',gov(yapilmaTarihi=d(3)))[0]==400)
kontrol('doğumdan önceki tarih → 400', api(a,'POST',f'/api/hayvanlar/{pA}/asilar',gov(yapilmaTarihi=d(-2000)))[0]==400)
kontrol('sonraki doz yapılma tarihinden önce → 400', api(a,'POST',f'/api/hayvanlar/{pA}/asilar',gov(sonrakiDozTarihi=d(-9)))[0]==400)
kontrol('tarih alanı eksik → 400', api(a,'POST',f'/api/hayvanlar/{pA}/asilar',{'asiAdi':'Kuduz'})[0]==400)
r=api(b,'POST',f'/api/hayvanlar/{pA}/asilar',gov(asiAdi='Sahte')); kontrol('başkasının hayvanına ekleme → 404, kayıt yok', r[0]==404 and q("select count(*) from AsiKayitlari where AsiAdi='Sahte'")==[(0,)], r[0])
kontrol('olmayan hayvana ekleme → 404', api(a,'POST','/api/hayvanlar/99999/asilar',gov())[0]==404)
for t in TEMIZ: q(t)
print('KALAN HATA:',fail)
