"""Hizmet raporunu geçici SQLite veritabanında gerçek HTTP istekleriyle sınar."""
import http.cookiejar
import json
import os
import re
import socket
import sqlite3
import subprocess
import tempfile
import time
from contextlib import closing
from pathlib import Path
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode
from urllib.request import HTTPCookieProcessor, ProxyHandler, build_opener

PROJE = Path(__file__).resolve().parents[1] / "VeterinerKlinikRandevuSistemi"
DLL = PROJE / "bin/Debug/net10.0/VeterinerKlinikRandevuSistemi.dll"
RAPOR = "/api/raporlar/hizmetler"


def veri_ekle(db):
    db.execute("PRAGMA foreign_keys=ON")
    db.executescript("""
        INSERT INTO Klinikler(Ad,AcilisSaati,KapanisSaati)
            VALUES ('Pati','09:00:00','17:00:00'), ('Boncuk','09:00:00','17:00:00');
        INSERT INTO Hizmetler(Ad,KlinikId,Ucret,SureDakika)
            VALUES ('Muayene',1,'125.75',45), ('Muayene',2,'100.50',45), ('Aşı',1,'50.20',45);
        INSERT INTO Hayvanlar(Ad,Tur,DogumTarihi,Kilo,SahipId)
            SELECT 'Pamuk','Kedi','2020-01-01',4,Id FROM AspNetUsers WHERE Ad='UyeTest';
        INSERT INTO Veterinerler(KlinikId,KullaniciId)
            SELECT 1,Id FROM AspNetUsers WHERE Ad='HekimBir';
        INSERT INTO Veterinerler(KlinikId,KullaniciId)
            SELECT 2,Id FROM AspNetUsers WHERE Ad='HekimIki';
        INSERT INTO VeterinerHizmetler(VeterinerId,HizmetId) VALUES (1,1),(2,2),(1,3);
    """)
    # İki sınırdaki kayıtlar dahil, hemen dışındakiler hariç olmalı.
    kayitlar = [
        (1, "2026-11-30 23:59:59", "10.00", 3),
        (1, "2026-12-01 00:00:00", "125.75", 3),
        (1, "2026-12-02 12:00:00", "125.75", 0),
        (1, "2026-12-03 12:00:00", "125.75", 1),
        (1, "2026-12-04 12:00:00", "125.75", 2),
        (1, "2026-12-05 12:00:00", "125.75", 4),
        (3, "2026-12-07 12:00:00", "50.10", 3),
        (3, "2026-12-08 12:00:00", "50.20", 3),
        (2, "2026-12-31 23:59:59", "100.50", 3),
        (1, "2027-01-01 00:00:00", "300.00", 3),
    ]
    for hizmet, tarih, ucret, durum in kayitlar:
        db.execute("""INSERT INTO Randevular
            (HayvanId,VeterinerId,HizmetId,Baslangic,Bitis,SureDakika,Ucret,Durum)
            VALUES (1,?,?,?,datetime(?,'+45 minutes'),45,?,?)""",
            (2 if hizmet == 2 else 1, hizmet, tarih, tarih, ucret, durum))
    db.execute("UPDATE Hizmetler SET Ucret='999.99' WHERE Id=1")
    db.commit()


def kontrol(adres, dosya):
    def oturum():
        return build_opener(ProxyHandler({}), HTTPCookieProcessor(http.cookiejar.CookieJar()))

    def istek(kullanici, yol, kod=200, veri=None):
        try:
            yanit = kullanici.open(adres + yol, veri, timeout=10)
        except HTTPError as hata:
            yanit = hata
        with yanit:
            assert yanit.status == kod, (yol, yanit.status, kod)
            return yanit.read().decode()

    def form(kullanici, yol, **alanlar):
        sayfa = istek(kullanici, yol)
        token = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', sayfa)
        alanlar["__RequestVerificationToken"] = token.group(1)
        istek(kullanici, yol, veri=urlencode(alanlar).encode())

    istek(oturum(), RAPOR, 401)
    for ad in ("HekimBir", "HekimIki", "UyeTest"):
        uye = oturum()
        form(uye, "/Hesap/Kayit", Ad=ad, Soyad="Test", Email=ad+"@example.org",
             Sifre="Test123!", SifreTekrar="Test123!")
    uye = oturum()
    form(uye, "/Hesap/Giris", Email="UyeTest@example.org", Sifre="Test123!")
    istek(uye, RAPOR, 403)
    admin = oturum()
    form(admin, "/Hesap/Giris", Email="B241210081@sakarya.edu.tr", Sifre="sau")

    def rapor(filtre=""):
        return json.loads(istek(admin, RAPOR + filtre))

    assert rapor() == {"hizmetler": [], "toplamRandevu": 0, "toplamCiro": 0}
    for hata in ("klinikId=0", "bitis=2026-02-30", "baslangic=2026-12-31&bitis=2026-12-01"):
        istek(admin, RAPOR + "?" + hata, 400)
    with closing(sqlite3.connect(dosya)) as db:
        veri_ekle(db)
    aralik = "?baslangic=2026-12-01&bitis=2026-12-31"
    sonuc = rapor(aralik)
    assert sonuc["toplamRandevu"] == 8 and sonuc["toplamCiro"] == 326.55, sonuc
    assert sonuc["hizmetler"] == [
        dict(hizmetAdi="Muayene", randevuSayisi=6, bekliyor=1, onayli=1, reddedildi=1,
             iptal=1, tamamlandi=2, ciro=226.25),
        dict(hizmetAdi="Aşı", randevuSayisi=2, bekliyor=0, onayli=0, reddedildi=0,
             iptal=0, tamamlandi=2, ciro=100.30)]
    assert rapor(aralik + "&klinikId=1")["toplamCiro"] == 226.05
    assert rapor("?baslangic=2026-12-02&bitis=2026-12-02")["toplamCiro"] == 0
    assert rapor("?bitis=2026-11-30")["toplamCiro"] == 10
    assert rapor("?baslangic=2027-01-01")["toplamCiro"] == 300
    assert rapor()["toplamCiro"] == 636.55
    panel = istek(admin, "/Admin")
    assert "636,55" in panel and f'href="{RAPOR}"' in panel
    print("GEÇTİ - Hizmet raporu, filtreler, yetki ve panel toplamı")


if __name__ == "__main__":
    with socket.socket() as soket:
        soket.bind(("127.0.0.1", 0))
        adres = f"http://127.0.0.1:{soket.getsockname()[1]}"
    with tempfile.TemporaryDirectory() as klasor:
        dosya = Path(klasor) / "rapor.db"
        ortam = dict(os.environ, ConnectionStrings__DefaultConnection=f"Data Source={dosya}",
                     Logging__LogLevel__Default="Error", DemoVeri__Etkin="false")
        sunucu = subprocess.Popen(["dotnet", str(DLL), "--urls", adres], cwd=PROJE, env=ortam)
        try:
            for _ in range(120):
                if sunucu.poll() is not None:
                    raise RuntimeError("Sunucu başlatılamadı.")
                try:
                    with build_opener(ProxyHandler({})).open(adres, timeout=10):
                        break
                except URLError:
                    time.sleep(0.15)
            else:
                raise TimeoutError("Sunucu yanıt vermedi.")
            if not dosya.exists():
                raise RuntimeError("Geçici veritabanı oluşturulamadı.")
            kontrol(adres, dosya)
        finally:
            if sunucu.poll() is None:
                sunucu.terminate()
            sunucu.wait(timeout=10)
