; Çukurova Gönüllü — Windows kurulum dosyası (Inno Setup 6)
; GitHub Actions bu dosyayla CukurovaGonullu-Kurulum-<sürüm>.exe üretir.

#ifndef Surum
  #define Surum "1.0.0"
#endif

[Setup]
AppId={{6E2C7F3A-4B1D-4C8E-9A57-C0B1E5D3A219}
AppName=Çukurova Gönüllü
AppVersion={#Surum}
AppVerName=Çukurova Gönüllü {#Surum}
AppPublisher=Raks&Ay Yazılım
AppPublisherURL=https://kizilaycukurovagonullu.com.tr
AppSupportURL=https://kizilaycukurovagonullu.com.tr
AppComments=Kızılay Adana Çukurova Şubesi Gönüllü ve Saha Yönetim Sistemi — Raks&Ay Yazılım tarafından şubeye armağandır
DefaultDirName={autopf}\Cukurova Gonullu
DefaultGroupName=Çukurova Gönüllü
DisableProgramGroupPage=yes
OutputDir=cikti
OutputBaseFilename=CukurovaGonullu-Kurulum-{#Surum}
SetupIconFile=CukurovaGonullu.Masaustu\Assets\ikon.ico
UninstallDisplayIcon={app}\CukurovaGonullu.exe
WizardImageFile=kurulum-yan.bmp
WizardSmallImageFile=kurulum-kucuk.bmp
Compression=lzma2/max
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin
WizardStyle=modern

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Kısayollar:"

[Files]
Source: "yayin\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Çukurova Gönüllü"; Filename: "{app}\CukurovaGonullu.exe"
Name: "{group}\Çukurova Gönüllü'yü kaldır"; Filename: "{uninstallexe}"
Name: "{autodesktop}\Çukurova Gönüllü"; Filename: "{app}\CukurovaGonullu.exe"; Tasks: masaustu

[Run]
Filename: "{app}\CukurovaGonullu.exe"; Description: "Çukurova Gönüllü'yü başlat"; Flags: nowait postinstall skipifsilent
