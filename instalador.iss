; Roteiro do instalador do Meus Gastos (Inno Setup)
#define NomeApp "Meus Gastos"
; A cada versão nova, mude aqui e também no ControleGastos.csproj
#define VersaoApp "1.1.0"
#define Autor "Vinicius Maia"
#define SiteApp "https://www.vitrapi.com/"

[Setup]
; Identidade do programa: NUNCA mude esse código, ele liga uma versão nova à antiga
AppId={{8F3C2A71-4B5D-4E9A-A1C3-6D7E8F9A0B12}
AppName={#NomeApp}
AppVersion={#VersaoApp}
AppPublisher={#Autor}
AppPublisherURL={#SiteApp}
; Instala na pasta de programas do usuario, sem pedir senha de administrador
PrivilegesRequired=lowest
DefaultDirName={autopf}\Meus Gastos
DisableProgramGroupPage=yes
; Onde o instalador pronto vai ficar (nome fixo = link de download que nunca muda)
OutputDir=instalador
OutputBaseFilename=MeusGastos-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\MeusGastos.exe

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "publish\ControleGastos.exe"; DestDir: "{app}"; DestName: "MeusGastos.exe"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#NomeApp}"; Filename: "{app}\MeusGastos.exe"
Name: "{autodesktop}\{#NomeApp}"; Filename: "{app}\MeusGastos.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\MeusGastos.exe"; Description: "{cm:LaunchProgram,{#NomeApp}}"; Flags: nowait postinstall skipifsilent