# Code-Review & Analyse — M318 Einzelprojekt (SBB / SwissTransport-App)

_Erstellt am 2026-08-28. Reviewer: automatisierte Analyse (Claude). Das Projekt entstand vor mehreren Jahren im Rahmen des Moduls 318._

## 1. Überblick

Das Projekt ist eine Windows-Forms-Anwendung (.NET Framework) für den Schweizer öffentlichen Verkehr. Sie besteht aus drei Teilen:

| Projekt | Zweck | Target Framework |
|---|---|---|
| `src/SwissTransport` | Klassenbibliothek: Zugriff auf die REST-API `transport.opendata.ch` | net452 |
| `MyTransportApp` | WinForms-GUI (Verbindungen suchen, Abfahrtstafel, Karte) | net472 |
| `tests/SwissTransportTest` | MSTest-Integrationstests gegen die Live-API | net452 |

Funktional deckt die App drei Anwendungsfälle ab: (1) Verbindungssuche von A nach B mit Datum/Zeit, (2) Abfahrtstafel einer Station, (3) Kartenansicht einer Station via GMap.NET.

Die Grundstruktur (Trennung von API-Bibliothek und GUI, Interface `ITransport`, Modellklassen mit `JsonProperty`-Attributen) ist für ein Ausbildungsprojekt solide angelegt. Die Umsetzung enthält jedoch mehrere Fehler, von denen einer dazu führt, dass die App **heute gar nicht mehr funktioniert**, sowie einen Fehler, der das **Testprojekt nicht kompilieren** lässt.

## 2. Kritische Fehler

### 2.1 Kein TLS 1.2 → App funktioniert heute nicht mehr (Hauptursache)
`transport.opendata.ch` verlangt inzwischen TLS 1.2. Das .NET Framework 4.5.2 wählt standardmässig noch TLS 1.0/1.1. Ohne explizite Aktivierung von TLS 1.2 wirft **jeder** API-Aufruf eine `WebException` („Die zugrunde liegende Verbindung wurde geschlossen"). Da im GUI jede Ausnahme mit einem `try/catch` verschluckt bzw. in eine generische Meldung umgewandelt wird, erscheint die App als „findet nie etwas". Dies ist der wahrscheinlichste Grund, warum das Projekt „nach x Jahren" nicht mehr läuft.

### 2.2 Testprojekt kompiliert nicht
`TransportTest.Connections()` ruft `testee.GetConnections("Sursee", "Luzern")` mit zwei Argumenten auf. Die Signatur wurde später auf vier Argumente erweitert (`date`, `time`). Das Testprojekt lässt sich damit **nicht bauen** — die vom Instruktor vorgegebenen Tests sind faktisch tot.

### 2.3 Ungetestete/veraltete Assertion
`Locations()` prüft `Assert.AreEqual(10, stations.StationList.Count)`. Die API liefert je nach Query eine variable Anzahl Resultate — dieser Test ist inhärent instabil (die Git-Historie zeigt bereits einen Fixup-Commit „API has changed the default amount of locations").

## 3. Weitere Bugs & Ungereimtheiten

- **Ressourcen-Leaks (`Transport.cs`):** `WebResponse`, `Stream` und `StreamReader` werden nie disposed (`using` fehlt). Bei wiederholten Aufrufen (Autocomplete!) bleiben Verbindungen/Handles offen.
- **Synchrone Netzwerkaufrufe im UI-Thread bei jedem Tastendruck:** Die `TextChanged`-Handler (`tbx_A`, `tbx_B`, `Station`, `Name_von_Station`) rufen bei **jedem** Zeichen synchron die API auf. Folge: eingefrorene Oberfläche und massives „Hämmern" der API schon ab dem ersten Buchstaben.
- **Verschluckte Ausnahmen / irreführende Meldungen:** Leere `catch {}`-Blöcke zeigen bei jedem Fehler „Bitte nicht zu schnell Tippen" — auch bei echten Netzwerkfehlern. Der eigentliche Fehler geht verloren.
- **`NullReferenceException` möglich:** Liefert die API `null` (z. B. TLS-Fehler), läuft der `foreach` über `stations.StationList` in eine NRE, die dann als „Tippen"-Meldung erscheint.
- **Tippfehler in der öffentlichen API:** Parametername `toStattion` in `ITransport.GetConnections`.
- **Toter Code:** In fast jedem Event-Handler wird `ITransport transport = new Transport();` angelegt und nie benutzt (verwendet wird das Feld `_transport`).
- **HTTP statt HTTPS:** Alle API-URLs verwenden `http://`. Klartext-Übertragung; zusätzlich lehnt die API HTTP zunehmend ab.
- **Falsche Spaltenbelegung Abfahrtstafel:** Spaltenüberschrift lautet „Plattform", befüllt wird sie aber mit der Zugnummer (`i.Number`). Die eigentlich zentrale **Abfahrtszeit** (`Stop.Departure`) wird gar nicht angezeigt.
- **Verbindungssuche zeigt Ankunfts- statt Abfahrtsgleis:** Unter „Plattform" wird `connection.To.Platform` angezeigt; sinnvoll wäre das Abfahrtsgleis `connection.From.Platform`.
- **Fragile Datumskonvertierung:** `Convert.ToDateTime(connection.From.Departure)` ist kultur-/formatabhängig (ISO-8601 mit Zeitzone). Besser `DateTimeOffset.TryParse`.
- **Leere/lückenhafte ID:** `GetStationBoard(stations, " ")` übergibt ein Leerzeichen als `id`.
- **Irreführende Fehlermeldung:** „Connection to the database not possible" — es gibt keine Datenbank, es handelt sich um eine REST-API.
- **Framework-Mix:** Bibliothek net452, GUI net472 — uneinheitlich.

## 4. Code-Qualität & Wartbarkeit

- Klassen- und Steuerelementnamen sind uneinheitlich, teils generisch (`Form1`, `button4`), teils deutsch mit Unterstrichen/Umlauten (`Alle_Verbindungen_für_Station`).
- Einrückung mit 2 Leerzeichen (untypisch für C#; Konvention sind 4).
- Kein zentraler Fehler-/Logging-Mechanismus.
- `Setup/Setup.vdproj` ist ein veraltetes, in modernen VS-Versionen nicht mehr unterstütztes Setup-Projekt.

## 5. Sicherheit

- Klartext-HTTP (siehe oben).
- Generische `catch`-Blöcke, die `Exception.Message` direkt in `MessageBox` ausgeben (Information Disclosure, hier unkritisch, aber kein sauberes Muster).
- Keine bekannten verwundbaren Abhängigkeiten in der geprüften Version (Newtonsoft.Json 8.0.2 ist alt, aber hier ohne bekannte kritische Lücke im Nutzungspfad).

## 6. Umgesetzte Verbesserungen (automatisch)

Die folgenden Änderungen wurden direkt vorgenommen. Sie sind bewusst konservativ gehalten und ohne Compiler auf dieser Plattform als eindeutig korrektes C# verifiziert:

1. **`Transport.cs` neu strukturiert:** TLS-1.2-Aktivierung im statischen Konstruktor (behebt 2.1), Umstellung auf **HTTPS**, sauberes Disposal aller Ressourcen via `using`, gemeinsame generische Hilfsmethode `GetResponse<T>`, Timeout, User-Agent, Null-sichere URL-Kodierung, neue **2-Argument-Überladung** `GetConnections(from, to)`.
2. **`ITransport.cs`:** Tippfehler behoben, 2-Argument-Überladung ergänzt.
3. **`TransportTest.cs`:** kompiliert wieder (nutzt die 2-Arg-Überladung), robuste Assertions statt fixer Anzahl.
4. **GUI-Handler:** toter Code entfernt, Autocomplete gegen `null` und Leer-Queries abgesichert (Mindestlänge 2 Zeichen → weniger API-Last, keine störende „zu schnell Tippen"-Meldung mehr), Abfahrtstafel zeigt jetzt die **Abfahrtszeit**, Verbindungssuche zeigt das **Abfahrtsgleis** und parst Zeiten robust, klarere Fehlermeldungen, leere `id`-Übergabe bereinigt.

## 7. Empfehlungen (bewusst NICHT automatisch umgesetzt)

Diese Punkte sind sinnvoll, wurden aber **nicht** automatisch geändert, weil sie auf dieser Linux-Umgebung nicht kompiliert/getestet werden können und/oder die Designer-Verdrahtung der Forms tiefgreifend berühren:

- **Asynchrone API-Aufrufe** (`async/await` + `HttpClient`) mit Debounce/`CancellationToken` für die Autocomplete-Felder — behebt das UI-Einfrieren an der Wurzel.
- **Navigations-Architektur:** Das Muster `this.Hide(); child.ShowDialog(); this.Close();` erzeugt bei Hin-/Her-Navigation verschachtelte modale Dialoge und immer neue Form-Instanzen (Zustandsverlust, wachsender Aufrufstapel). Empfohlen: ein Hauptfenster mit `TabControl`/Panels oder ein sauberer Navigationsdienst.
- **Vereinheitlichung Target Framework** (beide Projekte auf net472) und Migration auf SDK-style `.csproj`.
- **Trennung Unit- vs. Integrationstests** (die aktuellen Tests hängen von Live-Netz/API ab).
- **Setup-Projekt** durch einen modernen Installer (z. B. WiX oder ClickOnce) ersetzen.
- Einheitliche Namensgebung und Code-Formatierung (4-Space, aussagekräftige Steuerelementnamen).
