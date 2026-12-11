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
import threading
d=lambda n:(date.today()+timedelta(days=n)).isoformat()
TEMIZ=("delete from Randevular where VeterinerId in (select Id from Veterinerler where KlinikId in (select Id from Klinikler where Ad like 'TestKlinik%'))",
 "delete from Klinikler where Ad like 'TestKlinik%'",
 "delete from Veterinerler where KullaniciId in (select Id from AspNetUsers where Email like '%@test.com')",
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
b.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Karabas',Tur='Köpek',DogumTarihi=d(-800),Kilo='20')
pA=q("select Id from Hayvanlar where Ad='Pamuk'")[0][0]; pB=q("select Id from Hayvanlar where Ad='Karabas'")[0][0]
gun=date.today()+timedelta(days=2); gunNo=(gun.weekday()+1)%7; G=gun.isoformat()
q("insert into Klinikler(Ad,AcilisSaati,KapanisSaati) values('TestKlinik','09:00:00','17:00:00'),('TestKlinik2','09:00:00','17:00:00')")
k1,k2=[r[0] for r in q("select Id from Klinikler where Ad like 'TestKlinik%' order by Ad")]
q(f"insert into Hizmetler(Ad,SureDakika,Ucret,KlinikId) values('Muayene',30,'250.0',{k1}),('Aşı',15,'100.0',{k1}),('Muayene',30,'300.0',{k2})")
hM,hA,hM2=[r[0] for r in q(f"select Id from Hizmetler where KlinikId in ({k1},{k2}) order by Id")]
q(f"insert into Veterinerler(KullaniciId,KlinikId) select Id,{k1} from AspNetUsers where Email='hekim@test.com'")
vid=q(f"select Id from Veterinerler where KlinikId={k1}")[0][0]
q(f"insert into VeterinerHizmetler(VeterinerId,HizmetId) values({vid},{hM})")   # hekim sadece Muayene veriyor
q(f"insert into Musaitlikler(VeterinerId,Gun,BaslangicSaati,BitisSaati) values({vid},{gunNo},'09:00:00','12:00:00')")
sayi=lambda: q("select count(*) from Randevular")[0][0]
al=lambda u,hayvan,hizmet,vet,saat,tarih=G,tok=True: (u.post if tok else (lambda p,t,**x: u.req(p,x)))('/Randevu/Al','/',hayvanId=hayvan,hizmetId=hizmet,tarih=tarih,veterinerId=vet,baslangic=saat)

print('-- Erişim')
kontrol('anonim /Randevu → girişe yönlenir', anon.req('/Randevu')[0]==302 and 'Giris' in anon.req('/Randevu')[2])
kontrol('anonim randevu POST → girişe yönlenir', anon.req('/Randevu/Al',dict(hayvanId=pA,hizmetId=hM,tarih=G,veterinerId=vid,baslangic='10:00'))[0]==302 and sayi()==0)
kontrol('admin randevu sayfasına giremez (Üye rolü gerekir)', 'ErisimEngellendi' in adm.req('/Randevu/Al')[2])
kontrol('üye randevu sayfasını açar', a.req('/Randevu')[0]==200 and a.req('/Randevu/Al')[0]==200)
print('-- Sahiplik (başkasının hayvanı)')
kontrol('B, A\'nın hayvanıyla arama sayfasını açamaz → 404', b.req(f'/Randevu/Al?hayvanId={pA}')[0]==404)
r=al(b,pA,hM,vid,'10:00'); kontrol('B, A\'nın hayvanına randevu alamaz (kayıt oluşmaz)', sayi()==0, r[0])
kontrol('olmayan hayvan id → 404', a.req('/Randevu/Al?hayvanId=99999')[0]==404)
print('-- Formu kurcalama')
r=al(a,pA,hM,vid,'10:00',tok=False); kontrol('antiforgery token olmadan POST reddedilir (400)', r[0]==400 and sayi()==0, r[0])
al(a,pA,hA,vid,'10:00'); kontrol('hekimin vermediği hizmet (Aşı) reddedilir', sayi()==0)
al(a,pA,hM2,vid,'10:00'); kontrol('başka kliniğin hizmeti bu hekimle alınamaz', sayi()==0)
al(a,pA,hM,99999,'10:00'); kontrol('olmayan hekim reddedilir', sayi()==0)
al(a,pA,hM,vid,'13:00'); kontrol('mesai dışı saat reddedilir', sayi()==0)
al(a,pA,hM,vid,'10:00',tarih=d(-1)); kontrol('geçmiş tarih reddedilir', sayi()==0)
r=a.post('/Randevu/Al','/Randevu/Al',hayvanId=pA,hizmetId=hM,tarih=G,veterinerId=vid); kontrol('saat gönderilmezse kayıt oluşmaz', sayi()==0)
kontrol('olmayan hizmet → 404', a.req(f'/Randevu/Al?hayvanId={pA}&hizmetId=99999&tarih={G}')[0]==404)
print('-- Geçerli akış')
r=al(a,pA,hM,vid,'10:00'); kontrol('A kendi hayvanına randevu alır → listeye yönlenir', r[0]==302 and r[2].endswith('/Randevu') and sayi()==1, (r[0],r[2]))
satir=q("select r.HayvanId,r.SureDakika,r.Ucret,r.Durum from Randevular r")[0]
kontrol('fiyat/süre hizmetten kopyalanır, durum Bekliyor, sahip doğru', satir[0]==pA and satir[1]==30 and float(satir[2])==250 and satir[3]==0, satir)
kontrol('A listesinde randevu görünür', 'Pamuk' in a.req('/Randevu')[1])
kontrol('B listesinde A\'nın randevusu YOK', 'Pamuk' not in b.req('/Randevu')[1] and 'Dr. Zeynep' not in b.req('/Randevu')[1])
al(b,pB,hM,vid,'10:15'); kontrol('çakışan saat reddedilir', sayi()==1)
print('-- Aynı saate aynı anda iki istek')
sonuc=[]
def dene(u,h): al(u,h,hM,vid,'11:00')
ts=[threading.Thread(target=dene,args=(a,pA)),threading.Thread(target=dene,args=(b,pB))]
[t.start() for t in ts]; [t.join() for t in ts]
kontrol('eşzamanlı iki istekten yalnızca biri kaydolur', q(f"select count(*) from Randevular where Baslangic like '{G} 11:00%'")==[(1,)], q("select Baslangic from Randevular"))
for t in TEMIZ: q(t)
print('KALAN HATA:',fail)
