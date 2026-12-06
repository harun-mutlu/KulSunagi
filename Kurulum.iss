; Kül Sunağı installer (Inno Setup 6). Derleme: önce Derleyici.DerlePaket (Build/Paket, sıkıştırmasız), sonra
;   "D:\OyunGelistirme\Araclar\InnoSetup\ISCC.exe" Kurulum.iss  →  Build\KulSunagi_Kurulum_<sürüm>.exe
; Oyun yalnız Windows'un kendi kütüphanelerini kullanır (.NET, Mono ve C++ çalışma zamanı oyunun içinde).
; Kurulum yine de bilgisayarı denetler: 64 bit Windows 10/11, DirectX 11, Visual C++ x64 çalışma zamanı
; (yoksa Microsoft'tan indirip kurar).

#define Ad "Kül Sunağı"
; Sürüm yayın betiğinden gelir (ISCC /DSurum=x.y.z); elle derlerken bu değer kullanılır
#ifndef Surum
  #define Surum "0.3.0"
#endif
#define Exe "KulSunagi.exe"

[Setup]
AppId={{6B0F3C1E-9A47-4C2B-8E55-4B1D2F7A9C30}
AppName={#Ad}
AppVersion={#Surum}
AppVerName={#Ad} {#Surum}
AppPublisher=Harun
DefaultDirName={autopf}\{#Ad}
DefaultGroupName={#Ad}
DisableProgramGroupPage=yes
; Yönetici izni istemez; yalnız eksik C++ çalışma zamanı kurulurken Windows izin sorar
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=Build
OutputBaseFilename=KulSunagi_Kurulum_{#Surum}
UninstallDisplayIcon={app}\{#Exe}
UninstallDisplayName={#Ad}
WizardStyle=modern
; En sıkı sıkıştırma: tek blok LZMA2, 256 MB sözlük (kurulumda ~260 MB bellek yeter)
Compression=lzma2/ultra64
SolidCompression=yes
LZMAUseSeparateProcess=yes
LZMADictionarySize=262144
LZMANumFastBytes=273
CloseApplications=yes

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "Masaüstüne kısayol koy"; GroupDescription: "Kısayollar:"

[Files]
Source: "Build\Paket\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "*_DoNotShip,*_DoNotShip\*,*.pdb"

[Icons]
Name: "{group}\{#Ad}"; Filename: "{app}\{#Exe}"
Name: "{group}\{#Ad} kaldır"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#Ad}"; Filename: "{app}\{#Exe}"; Tasks: masaustu

[Run]
Filename: "{app}\{#Exe}"; Description: "{#Ad} oyununu başlat"; Flags: nowait postinstall skipifsilent
; Oyunun içinden gelen sessiz güncellemede kurulum bitince oyun kendiliğinden yeniden açılır
Filename: "{app}\{#Exe}"; Flags: nowait runasoriginaluser; Check: WizardSilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
const
  VcAdres = 'https://aka.ms/vs/17/release/vc_redist.x64.exe';
  VcDosya = 'vc_redist.x64.exe';

var
  IndirmeSayfasi: TDownloadWizardPage;
  VcGerekli: Boolean;

function VcKurulu: Boolean;
var
  Kurulu: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM64, 'SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64', 'Installed', Kurulu) and (Kurulu = 1);
  if not Result then
    Result := FileExists(ExpandConstant('{sys}\vcruntime140.dll')) and FileExists(ExpandConstant('{sys}\msvcp140.dll'));
end;

function InitializeSetup: Boolean;
begin
  Result := True;
  // DirectX 11 Windows 10/11'in parçası; yoksa sistem bozuktur, indirilecek bir paket yok
  if not FileExists(ExpandConstant('{sys}\d3d11.dll')) or not FileExists(ExpandConstant('{sys}\dxgi.dll')) then
  begin
    MsgBox('Bu bilgisayarda DirectX 11 bulunamadı. Windows Update ile Windows''u güncelleyip yeniden deneyin.', mbCriticalError, MB_OK);
    Result := False;
    Exit;
  end;
  VcGerekli := not VcKurulu;
end;

function IndirmeIlerleme(const Url, Dosya: String; const Ilerleme, Toplam: Int64): Boolean;
begin
  Result := True;
end;

procedure InitializeWizard;
begin
  IndirmeSayfasi := CreateDownloadPage('Eksik bileşenler indiriliyor', 'Oyunun çalışması için gereken Microsoft Visual C++ çalışma zamanı indiriliyor.', @IndirmeIlerleme);
end;

function UpdateReadyMemo(const Space, NewLine, MemoUserInfoInfo, MemoDirInfo, MemoTypeInfo, MemoComponentsInfo, MemoGroupInfo, MemoTasksInfo: String): String;
begin
  Result := MemoDirInfo + NewLine + NewLine;
  if MemoTasksInfo <> '' then Result := Result + MemoTasksInfo + NewLine + NewLine;
  Result := Result + 'Bilgisayar denetimi:' + NewLine + Space + '64 bit Windows: var' + NewLine + Space + 'DirectX 11: var' + NewLine;
  if VcGerekli then
    Result := Result + Space + 'Visual C++ çalışma zamanı: eksik, indirilip kurulacak'
  else
    Result := Result + Space + 'Visual C++ çalışma zamanı: var';
end;

function VcKur: Boolean;
var
  Kod: Integer;
begin
  Result := True;
  IndirmeSayfasi.Clear;
  IndirmeSayfasi.Add(VcAdres, VcDosya, '');
  IndirmeSayfasi.Show;
  try
    try
      IndirmeSayfasi.Download;
    except
      if IndirmeSayfasi.AbortedByUser then
        Log('İndirme kullanıcı tarafından durduruldu')
      else
        SuppressibleMsgBox('Visual C++ çalışma zamanı indirilemedi: ' + AddPeriod(GetExceptionMessage) + #13#10 + 'İnternet bağlantısını denetleyip yeniden deneyin.', mbCriticalError, MB_OK, IDOK);
      Result := False;
      Exit;
    end;
  finally
    IndirmeSayfasi.Hide;
  end;
  WizardForm.StatusLabel.Caption := 'Visual C++ çalışma zamanı kuruluyor...';
  // Kendi kurucusu yönetici izni ister (Windows izin penceresi açılır)
  if not ShellExec('runas', ExpandConstant('{tmp}\' + VcDosya), '/install /quiet /norestart', '', SW_SHOW, ewWaitUntilTerminated, Kod) then
  begin
    SuppressibleMsgBox('Visual C++ çalışma zamanı kurulamadı (izin verilmedi).', mbCriticalError, MB_OK, IDOK);
    Result := False;
  end
  else if (Kod <> 0) and (Kod <> 1638) and (Kod <> 3010) then
  begin
    SuppressibleMsgBox('Visual C++ çalışma zamanı kurulamadı (kod ' + IntToStr(Kod) + ').', mbCriticalError, MB_OK, IDOK);
    Result := False;
  end;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpReady) and VcGerekli then
  begin
    Result := VcKur;
    if Result then VcGerekli := False;
  end;
end;
