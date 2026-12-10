; ============================================================
;  Installateur de GameNest (Inno Setup 6 - https://jrsoftware.org)
;
;  1) Publier GameNest dans Visual Studio (dossier "Publish")
;  2) Ouvrir ce fichier avec Inno Setup, puis Build > Compile
;  3) L'installateur est créé dans Installer\Output\
;
;  Les versions publiques sont créées automatiquement par GitHub
;  (onglet Actions > "Publier une version") : le numéro est passé ici
;  avec /DMyAppVersion=x.y.z. La valeur ci-dessous sert aux tests locaux.
; ============================================================

#define MyAppName "GameNest"
#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#define MyAppExeName "GameNest.exe"

[Setup]
; Identifiant unique de GameNest : NE PAS le changer entre deux versions
; (c'est grâce à lui que Windows sait qu'il s'agit d'une mise à jour)
AppId={{67F20727-A30E-4BE4-8181-39CF6A65E5B5}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher=faucheur
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
DisableDirPage=auto

; Installation pour l'utilisateur, sans demander les droits administrateur
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog

ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

OutputDir=Output
OutputBaseFilename={#MyAppName}-Setup-{#MyAppVersion}
SetupIconFile=..\Nexus\nexus.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}

; Politique de confidentialité affichée pendant l'installation
InfoBeforeFile=confidentialite.txt

Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern

; Ferme GameNest s'il est ouvert pendant une mise à jour
CloseApplications=yes

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; Anciens fichiers de la version "Nexus" (avant le changement de nom)
Type: files; Name: "{app}\Nexus.exe"
Type: files; Name: "{autoprograms}\Nexus.lnk"
Type: files; Name: "{autodesktop}\Nexus.lnk"

[Files]
Source: "..\Publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
