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
TEMIZ=("delete from Randevular where HayvanId in (select h.Id from Hayvanlar h join AspNetUsers u on u.Id=h.SahipId where u.Email like '%@test.com')",
 "delete from Klinikler where Ad like 'TestKlinik%'",
 "delete from Veterinerler where KullaniciId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from Hayvanlar where SahipId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AspNetUserTokens where UserId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AspNetUserRoles where UserId in (select Id from AspNetUsers where Email like '%@test.com')",
 "delete from AspNetUsers where Email like '%@test.com'")
for t in TEMIZ: q(t)
def kayit(ad,mail):
    u=U(); u.post('/Hesap/Kayit','/Hesap/Kayit',Ad=ad,Soyad='Test',Email=mail,Sifre='abc123',SifreTekrar='abc123'); return u
ayse,mehmet,hA,hB,adm=kayit('Ayse','ayse@test.com'),kayit('Mehmet','mehmet@test.com'),U(),U(),U()
# Hekim hesapları: önce üye olarak kaydedilir, sonra Veteriner rolü ve profil eklenir (admin panelindeki akışın karşılığı)
for u,mail in ((hA,'hekima@test.com'),(hB,'hekimb@test.com')): u.post('/Hesap/Kayit','/Hesap/Kayit',Ad='Dr',Soyad=mail[:6],Email=mail,Sifre='abc123',SifreTekrar='abc123')
adm.post('/Hesap/Giris','/Hesap/Giris',Email='B241210081@sakarya.edu.tr',Sifre='sau')
q("insert into Klinikler(Ad,AcilisSaati,KapanisSaati) values('TestKlinik','09:00:00','17:00:00')")
kid=q("select Id from Klinikler where Ad='TestKlinik'")[0][0]
q(f"insert into Hizmetler(Ad,SureDakika,Ucret,KlinikId) values('Muayene',30,'250.0',{kid})"); hz=q(f"select Id from Hizmetler where KlinikId={kid}")[0][0]
for mail in ('hekima@test.com','hekimb@test.com'):
    q(f"insert into Veterinerler(KullaniciId,KlinikId) select Id,{kid} from AspNetUsers where Email='{mail}'")
    q(f"insert into AspNetUserRoles(UserId,RoleId) select u.Id,r.Id from AspNetUsers u,AspNetRoles r where u.Email='{mail}' and r.Name='Veteriner'")
vA,vB=[r[0] for r in q(f"select v.Id from Veterinerler v join AspNetUsers u on u.Id=v.KullaniciId where v.KlinikId={kid} order by u.Email")]
gun=date.today()+timedelta(days=2); gunNo=(gun.weekday()+1)%7; G=gun.isoformat()
q(f"insert into VeterinerHizmetler(VeterinerId,HizmetId) values({vA},{hz})"); q(f"insert into Musaitlikler(VeterinerId,Gun,BaslangicSaati,BitisSaati) values({vA},{gunNo},'09:00:00','12:00:00')")
# Çıkış yapıp hekim olarak yeniden giriş (rol çereze yeni girişte işlenir)
for u,mail in ((hA,'hekima@test.com'),(hB,'hekimb@test.com')):
    u.post('/Hesap/Cikis','/'); u.post('/Hesap/Giris','/Hesap/Giris',Email=mail,Sifre='abc123')
ayse.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Pamuk',Tur='Kedi',DogumTarihi=d(-800),Kilo='4')
mehmet.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Karabas',Tur='Köpek',DogumTarihi=d(-800),Kilo='20')
pA=q("select Id from Hayvanlar where Ad='Pamuk'")[0][0]; pB=q("select Id from Hayvanlar where Ad='Karabas'")[0][0]
def rv(hayvan,vet,gunfark,saat,durum):
    g=(date.today()+timedelta(days=gunfark)).isoformat(); bas=f"{g} {saat}:00"; son=f"{g} {saat[:3]}{int(saat[3:])+30:02d}:00"
    q(f"insert into Randevular(HayvanId,VeterinerId,HizmetId,Baslangic,Bitis,SureDakika,Ucret,Durum) values({hayvan},{vet},{hz},'{bas}','{son}',30,'250.0',{durum})")
    return q("select max(Id) from Randevular")[0][0]
r1=rv(pA,vA,2,'10:00',0)   # A'nın hayvanı, hekim A, bekliyor
r2=rv(pB,vB,2,'10:00',0)   # B'nin hayvanı, hekim B, bekliyor
r3=rv(pA,vA,-1,'10:00',1)  # geçmiş, onaylı (muayene notu girilebilir)
r4=rv(pA,vA,2,'11:00',1)   # gelecek, onaylı
r5=rv(pA,vA,-2,'09:00',2)  # reddedilmiş
durum=lambda i:q(f"select Durum from Randevular where Id={i}")[0][0]
post=lambda u,yol,**f:u.post(yol,'/',**f)

print('-- Rol ve erişim')
kontrol('üye randevu yönetimine giremez', 'ErisimEngellendi' in ayse.req('/Randevu/Yonetim')[2])
post(ayse,f'/Randevu/Onayla/{r1}'); kontrol('üye onaylayamaz (durum değişmez)', durum(r1)==0)
kontrol('anonim yönetim → girişe yönlenir', 'Giris' in U().req('/Randevu/Yonetim')[2])
r=hA.req('/Randevu/Yonetim'); kontrol('hekim A yönetim sayfasını açar', r[0]==200)
kontrol('hekim A yalnız kendi randevularını görür (Pamuk var, Karabas yok)', 'Pamuk' in r[1] and 'Karabas' not in r[1])
kontrol('hekim B A\'nın randevusunu görmez', 'Pamuk' not in hB.req('/Randevu/Yonetim')[1])
kontrol('admin tüm randevuları görür', all(x in adm.req('/Randevu/Yonetim')[1] for x in ('Pamuk','Karabas')))
print('-- Onay / ret')
rs=hB.post(f'/Randevu/Onayla/{r1}','/'); kontrol('hekim B, A\'nın randevusunu onaylayamaz → 404', rs[0]==404 and durum(r1)==0, rs[0])
rs=hB.post(f'/Randevu/Reddet/{r1}','/'); kontrol('hekim B, A\'nın randevusunu reddedemez → 404', rs[0]==404 and durum(r1)==0, rs[0])
kontrol('olmayan randevu → 404', hA.post('/Randevu/Onayla/99999','/')[0]==404)
rs=U().req(f'/Randevu/Onayla/{r1}',{}); kontrol('anonim onay POST → girişe yönlenir', rs[0]==302 and durum(r1)==0)
post(hA,f'/Randevu/Onayla/{r1}'); kontrol('hekim A kendi randevusunu onaylar', durum(r1)==1)
post(hA,f'/Randevu/Reddet/{r1}'); kontrol('karar verilmiş randevu tekrar değiştirilemez', durum(r1)==1)
post(adm,f'/Randevu/Reddet/{r2}'); kontrol('admin herhangi bir randevuya karar verebilir', durum(r2)==2)
post(hA,f'/Randevu/Onayla/{r5}'); kontrol('reddedilmiş randevu onaylanamaz', durum(r5)==2)
print('-- Muayene notu')
kontrol('hekim B, A\'nın randevusunun muayene formunu açamaz → 404', hB.req(f'/Randevu/Muayene/{r3}')[0]==404)
kontrol('üye muayene formunu açamaz', 'ErisimEngellendi' in ayse.req(f'/Randevu/Muayene/{r3}')[2])
kontrol('admin muayene formunu açamaz (yalnız Veteriner)', 'ErisimEngellendi' in adm.req(f'/Randevu/Muayene/{r3}')[2])
hB.post(f'/Randevu/Muayene/{r3}','/',MuayeneNotu='Sahte not'); kontrol('hekim B not ekleyemez', durum(r3)==1 and q(f"select MuayeneNotu from Randevular where Id={r3}")==[(None,)])
hA.post(f'/Randevu/Muayene/{r4}','/',MuayeneNotu='Erken not'); kontrol('süresi bitmemiş randevuya not eklenemez', durum(r4)==1)
hA.post(f'/Randevu/Muayene/{r3}','/',MuayeneNotu='   '); kontrol('boş not reddedilir', durum(r3)==1)
hA.post(f'/Randevu/Muayene/{r3}','/',MuayeneNotu='x'*2001); kontrol('2000 karakterden uzun not reddedilir', durum(r3)==1)
hA.post(f'/Randevu/Muayene/{r3}','/',MuayeneNotu='Genel durum iyi, kuduz aşısı yenilenecek.'); kontrol('hekim A süresi bitmiş onaylı randevuya not ekler → Tamamlandı', durum(r3)==3)
hA.post(f'/Randevu/Muayene/{r3}','/',MuayeneNotu='Notu ezmeye çalış'); kontrol('tamamlanmış randevunun notu değiştirilemez', q(f"select MuayeneNotu from Randevular where Id={r3}")==[('Genel durum iyi, kuduz aşısı yenilenecek.',)])
hA.post(f'/Randevu/Muayene/{r5}','/',MuayeneNotu='Reddedilene not'); kontrol('reddedilmiş randevuya not eklenemez', durum(r5)==2)
print('-- Muayene notu görünürlüğü')
kontrol('sahibi (Ayşe) notu hayvan sayfasında görür', 'kuduz aşısı yenilenecek' in ayse.req(f'/Hayvan/Detay/{pA}')[1])
kontrol('Mehmet, Ayşe\'nin hayvan sayfasını açamaz → 404', mehmet.req(f'/Hayvan/Detay/{pA}')[0]==404)
kontrol('Mehmet\'in randevu listesinde not yok', 'kuduz aşısı' not in mehmet.req('/Randevu')[1])
print('-- Üye iptali')
kontrol('Mehmet, Ayşe\'nin randevusunu iptal edemez → 404', mehmet.post(f'/Randevu/Iptal/{r4}','/')[0]==404 and durum(r4)==1)
kontrol('hekim (aynı zamanda üye) başkasının randevusunu iptal edemez → 404', hA.post(f'/Randevu/Iptal/{r4}','/')[0]==404 and durum(r4)==1)
kontrol('admin üye iptal ucunu kullanamaz', 'ErisimEngellendi' in adm.post(f'/Randevu/Iptal/{r4}','/')[2] and durum(r4)==1)
kontrol('antiforgery token olmadan iptal reddedilir (400)', ayse.req(f'/Randevu/Iptal/{r4}',{})[0]==400 and durum(r4)==1)
kontrol('tamamlanmış randevu iptal edilemez', (post(ayse,f'/Randevu/Iptal/{r3}'),durum(r3))[1]==3)
kontrol('reddedilmiş randevu iptal edilemez', (post(ayse,f'/Randevu/Iptal/{r5}'),durum(r5))[1]==2)
kontrol('Ayşe gelecekteki onaylı randevusunu iptal eder', (post(ayse,f'/Randevu/Iptal/{r4}'),durum(r4))[1]==4)
kontrol('iptal edilmiş randevu tekrar iptal edilemez / değişmez', (post(ayse,f'/Randevu/Iptal/{r4}'),durum(r4))[1]==4)
kontrol('iptal edilen randevu listede "İptal edildi" görünür', 'İptal edildi' in ayse.req('/Randevu')[1])
kontrol('iptal edilmiş randevuya hekim karar veremez', (post(hA,f'/Randevu/Onayla/{r4}'),durum(r4))[1]==4)
post(ayse,'/Randevu/Al',hayvanId=pA,hizmetId=hz,tarih=G,veterinerId=vA,baslangic='11:00')
kontrol('iptal edilen saat yeniden alınabilir (slot serbest kaldı)', q(f"select count(*) from Randevular where Baslangic like '{G} 11:00%' and Durum<>4")==[(1,)])

print('-- Üye düzenleme ve silme')
duzenle=f'/Randevu/Duzenle/{r1}'
sil=f'/Randevu/Sil/{r1}'
def zaman(i):
    return q(f"select Baslangic,Bitis,SureDakika,Ucret,Durum from Randevular where Id={i}")
ilk=zaman(r1)
kontrol('randevu sahibi düzenleme formunu açabilir', ayse.req(duzenle)[0]==200)
kontrol('başkasının düzenleme formu 404 döndürür', mehmet.req(duzenle)[0]==404)
kontrol('başkasının randevusu düzenlenemez veya silinemez',
        post(mehmet,duzenle,tarih=G,baslangic='09:00')[0]==404 and post(mehmet,sil)[0]==404 and zaman(r1)==ilk)
kontrol('düzenleme ve silme POST talepleri token gerektirir',
        ayse.req(duzenle,{'tarih':G,'baslangic':'09:00'})[0]==400 and ayse.req(sil,{})[0]==400)
post(ayse,sil)
kontrol('onaylı randevu doğrudan silinemez', zaman(r1)==ilk)
post(ayse,duzenle,tarih=G,baslangic='10:00')
kontrol('aynı saat seçilince mevcut onay korunur', zaman(r1)==ilk)
post(ayse,duzenle,tarih=G,baslangic='10:45')
kontrol('değişiklikte hizmet süresiyle çakışma engellenir', zaman(r1)==ilk)
post(ayse,duzenle,tarih=d(-1),baslangic='09:00')
kontrol('geçmiş tarihe taşınamaz', zaman(r1)==ilk)
post(ayse,duzenle,tarih=G,baslangic='09:45')
kontrol('randevu kendi eski saat aralığıyla çakışmaz',
        zaman(r1)==[(f'{G} 09:45:00', f'{G} 10:15:00', 30, ilk[0][3], 0)], zaman(r1))
q(f"update Hizmetler set SureDakika=120,Ucret='500.0' where Id={hz}")
yeni_gun=d(9)
fo=ayse.req(duzenle+'?tarih='+yeni_gun)
kontrol('yeni günün müsaitliği düzenleme ekranında açılır', fo[0]==200 and 'Yeni başlangıç saati' in fo[1])
ayse.post(duzenle,duzenle+'?tarih='+yeni_gun,tarih=yeni_gun,baslangic='11:30')
kontrol('kimlik, eski ücret ve süre korunur, yeni saat yeniden onay bekler',
        zaman(r1)==[(f'{yeni_gun} 11:30:00', f'{yeni_gun} 12:00:00', 30, ilk[0][3], 0)], zaman(r1))
sil_get=ayse.req(sil)[0]
kontrol('GET isteğiyle randevu silinmez', sil_get in (404, 405) and durum(r1)==0, sil_get)
post(ayse,sil)
kontrol('bekleyen randevu sahibi tarafından silinir', zaman(r1)==[])
post(ayse,f'/Randevu/Sil/{r4}')
kontrol('iptal edilmiş randevu sahibi tarafından silinir', zaman(r4)==[])
post(ayse,f'/Randevu/Sil/{r3}')
kontrol('tamamlanmış muayene ve not korunur', durum(r3)==3)

print('-- Hayvan silme ve randevu geçmişi')
hayvan_sil=f'/Hayvan/Sil/{pA}'
hayvan_detay=f'/Hayvan/Detay/{pA}'
kontrol('randevulu hayvan için silme ekranı yerine hayvan detayı açılır',
        ayse.req(hayvan_sil)[2]==hayvan_detay)
kontrol('başka üyenin hayvanını silme isteği 404 döndürür', post(mehmet,hayvan_sil)[0]==404)
kontrol('sahibin doğrudan silme isteğinde muayene geçmişi korunur',
        post(ayse,hayvan_sil)[2]==hayvan_detay
        and 'kuduz aşısı yenilenecek' in ayse.req(hayvan_detay)[1])
with sqlite3.connect(DB) as veritabani:
    veritabani.execute('PRAGMA foreign_keys=ON')
    try:
        veritabani.execute('DELETE FROM Hayvanlar WHERE Id=?', (pA,))
    except sqlite3.IntegrityError:
        kontrol('veritabanı randevulu hayvanın silinmesini engeller', True)
    else:
        veritabani.rollback()
        kontrol('veritabanı randevulu hayvanın silinmesini engeller', False)
ayse.post('/Hayvan/Ekle','/Hayvan/Ekle',Ad='Boncuk',Tur='Kedi',DogumTarihi=d(-800),Kilo='4')
boncuk=q("select Id from Hayvanlar where Ad='Boncuk'")[0][0]
post(ayse,f'/Hayvan/Sil/{boncuk}')
kontrol('randevusu olmayan hayvan silinebilir', q(f'SELECT Id FROM Hayvanlar WHERE Id={boncuk}')==[])

print('-- Yönetici silme ve muayene geçmişi')
gecmis=q(f"select Durum,MuayeneNotu,Ucret from Randevular where Id={r3}")
for sayfa, tablo, kimlik in (('Hizmet','Hizmetler',hz), ('Veteriner','Veterinerler',vA)):
    yol=f'/{sayfa}/Sil/{kimlik}'
    liste=f'/{sayfa}'
    kontrol(f'{sayfa} silme ekranı randevu varsa listeye dönüyor', adm.req(yol)[2]==liste)
    kontrol(f'{sayfa} doğrudan silme isteği kaydı ve muayene geçmişini koruyor',
            post(adm,yol)[2]==liste
            and q(f"select Id from {tablo} where Id={kimlik}")==[(kimlik,)]
            and q(f"select Durum,MuayeneNotu,Ucret from Randevular where Id={r3}")==gecmis)
    with sqlite3.connect(DB) as veritabani:
        veritabani.execute('PRAGMA foreign_keys=ON')
        try:
            veritabani.execute(f'DELETE FROM {tablo} WHERE Id=?', (kimlik,))
        except sqlite3.IntegrityError:
            kontrol(f'veritabanı randevuya bağlı {sayfa} kaydını koruyor', True)
        else:
            veritabani.rollback()
            kontrol(f'veritabanı randevuya bağlı {sayfa} kaydını koruyor', False)
kontrol('silinemeyen veterinerin rolü korunur', hA.req('/Randevu/Yonetim')[0]==200)
for t in TEMIZ: q(t)
print('KALAN HATA:',fail)
