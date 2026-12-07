# Zeiterfassung

Kleine Zeiterfassung für Windows (Terminalserver / RDS), geschrieben in C# (.NET 8, WinForms)
mit einer **gemeinsamen SQLite-Datenbank** für alle Mitarbeiter.

## Funktionen

- **Stechuhr**: Kommen/Gehen mit einem Klick, Statusanzeige („Anwesend seit …“), Tagesübersicht
- **Korrekturen**: eigene Zeiteinträge des aktuellen Tages anpassen oder löschen
- **Abwesenheiten**: Urlaub und Krank mit Zeitraum, Anmerkung und Urlaubskontingent
- **Auswertung**: Monatsübersicht (Ist-Stunden, Urlaubstage, Kranktage, Soll/Differenz),
  CSV-Export (deutsches Format, Excel-kompatibel)
- **Verwaltung** (nur Administrator): Mitarbeiter anlegen/bearbeiten/löschen, Wochenstunden,
  Urlaubstage, PIN, Windows-Benutzer, täglicher Pausenabzug

## Anmeldung

- Beim Start wählt jeder Mitarbeiter seinen Namen; ist eine PIN hinterlegt, wird sie abgefragt.
- Wurde dem Mitarbeiter sein **Windows-Benutzername** zugeordnet (Feld „Windows-Benutzer“),
  ist er vorausgewählt; ohne PIN erfolgt die Anmeldung sogar automatisch.
- Beim allerersten Start wird automatisch der Benutzer **Administrator** (ohne PIN) angelegt.
  → Sofort anmelden, unter **Verwaltung** eine PIN setzen und die Mitarbeiter anlegen.

## Bauen (einmalig, auf einem Windows-PC)

Voraussetzung: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

```bat
cd Zeiterfassung
dotnet publish -c Release -r win-x64 --self-contained false
```

Die fertige EXE liegt dann unter `bin\Release\net8.0-windows\win-x64\publish\Zeiterfassung.exe`.
Mit `--self-contained false` wird nur die .NET 8 **Desktop-Runtime** auf dem Server benötigt.
Ohne Runtime auf dem Server:

```bat
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

(liefert eine einzelne EXE ohne installiertes .NET)

## Installation auf dem Terminalserver / Dateiserver

1. Ordner anlegen, z. B. `\\SERVER\Daten\Zeiterfassung\`.
2. `Zeiterfassung.exe` dort ablegen (oder pro Client – sie braucht nur Leserechte auf die DB).
3. **Datenbank-Ordner** mit **Änderungsrechten für alle Mitarbeiter** freigeben,
   z. B. `\\SERVER\Daten\Zeiterfassung\DB\`.
4. Neben der EXE die Datei `Zeiterfassung.json` anlegen:

   ```json
   {
     "DatenbankPfad": "\\\\SERVER\\Daten\\Zeiterfassung\\DB\\Zeiterfassung.db"
   }
   ```

   (Pfad ohne Eintrag bzw. relative Angabe = Datenbankdatei neben der EXE. Wird die Datei beim
   ersten Start automatisch erzeugt, einfach nachträglich anpassen.)

5. Jeder Mitarbeiter startet `Zeiterfassung.exe` in seiner eigenen Sitzung – alle arbeiten
   gegen dieselbe Datenbankdatei.

### Hinweise für den Terminalserver-Betrieb

- Das Programm ist eine normale WinForms-Anwendung und läuft problemlos in RDS-Sitzungen;
  mehrere Sitzungen können gleichzeitig auf die Datenbank zugreifen.
- Für Netzwerkpfade (`\\…`) wird automatisch der klassische SQLite-Journalmodus verwendet
  (WAL nur bei lokalen Laufwerken), da WAL auf Netzfreigaben unzuverlässig ist. Gleichzeitige
  Zugriffe werden über ein 10-Sekunden-Lock-Timeout abgefedert – für typische Büroteams
  (bis ca. 20–30 gleichzeitige Nutzer) völlig ausreichend.
- **Backup**: Es genügt, die Datei `Zeiterfassung.db` regelmäßig zu sichern (z. B. nachts per
  Robocopy-Aufgabe). Vorhandene `-wal`/`-shm`-Dateien nur mitkopieren, wenn die App gerade läuft.

## Technik

- .NET 8, WinForms, `Microsoft.Data.Sqlite`
- Tabellen: `Employees`, `TimeEntries`, `Absences`, `Settings`
- Zeiten werden lokal (`yyyy-MM-dd HH:mm:ss`) gespeichert; der Tages-Pausenabzug
  (einstellbar, Standard 0 = aus) wird in der Auswertung berücksichtigt.
- Reine Code-UI ohne Designer-Dateien – jede Form ist eine normale `.cs`-Datei und direkt lesbar.
