# SNMP-Collector
Der SNMP-Collector ist ein Windows-Dienst, der SNMP-Status-Nachrichten in eine vorderfierte Datenbank schreibt.
Die SNMPCollector.exe kann als startbare Anwendung, sowie als Windows-Dienst genutzt werden.

## Installation

 1. Kopieren Sie die SNMPCollector.exe an einen sicheren Ort, von dem das Programm, bzw. der Windows-Dienst zukünftig gestartet werden soll.
 2. Starten Sie die SNMPCollector.exe per Doppelklick.
 3. Beenden Sie das Programm mit STRG + C.
 4. Bearbeiten Sie die automatisch erstellte config.ini nach Ihren Wünschen gemäß der weiter unten genannten Parameter.
 5. Installieren Sie den Dienst, indem Sie eine CMD.exe mit Administrator-Rechten starten und SNMPCollector.exe mit dem Parameter <strong>-installService </strong>ausführen.
 6. (Optional) Starten Sie den Dienst, indem Sie die SNMPCollector.exe mit dem Parameter <strong>-startService</strong> ausführen.

## DeInstallation

 1. Um den Dienst zu löschen, starten Sie eine CMD.exe mit Administrator-Rechten.
 2. (Optional) Falls der Dienst noch läuft, stoppen Sie den Dienst, indem Sie die SNMPCollector.exe mit dem Parameter <strong>-stopService</strong> starten.
 3. Führen Sie SNMPCollector.exe mit dem Parameter <strong>-unistallService</strong> aus.
 4. (Trap) Falls Sie die Dienste-MMC geöffnet haben, oder den Task-Manager, kommt es aufgrund eines Windows-Fehlers (das soll es ja geben) evtl. dazu, dass der Dienst erst dann gelöscht wird, wenn die Dienste-MMC, sowie der Task-Manager geschlossen werden. <br>Eine Neuinstallation ist auch erst dann möglich.

## Konfiguration
SNMPCollector.exe erwartet eine Datei namens config.ini neben sich, aus der sich das Programm seine Parameter zieht.
<strong>Wird die config.ini während des Betriebs des SNMP-Collector-Dienstes bearbeitet und gespeichert, werden die neuen Einstellungen austomatisch geladen. Ein manueller Neustart ist nicht nötig!</strong>

### Die automatisch generierte config.ini-Datei mit Anmerkungen:
>[SNMP]
>Port = 162 &emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;<- Der Port auf dem die SNMP-Nachrichten erwartet werden
>
>[Database]
>DatabaseAddress = 127.0.0.1 &emsp;&emsp;&emsp;&emsp;&emsp; <- Adresse oder Name des Datenbank-Servers
>DatabaseUsername = MyUserName &emsp;&emsp;<- Existierender Benutzer mit den Rechten CREATE_TABLE und INSERT (oder einfach allen...)
>DatabasePassword = MyPassword &emsp;&emsp; <- Passwort in Klartext. Nach dem ersten Start der Anwendung wird das Passwort verschlüsselt abgespeichert. <strong>Dieses verschlüsselte Passwort ist nur auf dem aktuellen Rechner gültig</strong>, da es die aktuelle Windows-Crypto-Instanz verwendet, die pro Rechner unikat ist.
>DatabaseType = MariaDB &emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;<- Datenbank-Typ. Kann MariaDB, MySQL oder Oarcle sein.
>DatabaseSchema = SNMPCollector &emsp;&emsp;<- Name der Datenbank-Instanz, auf der der angegebene Benutzer Rechte haben muss.
>UseUTC = False &emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;&emsp;<- Soll der Wert der Datenbank-Spalte 'ServerDateTime' in UTC oder lokaler System-Zeit gespeichert werden?
>IsDatabasePasswordCrypted = False &emsp;&emsp;<- Dieser Wert wird vom Programm auf 'True' gesetzt, wenn das Datenbank-Passwort verschlüsselt wird. Wenn ein neues Datenbank-Passwort in Klartext eingegeben wird, muss dieser Wert manuell auf 'False' gesetzt werden.

Die Datenbank-Tabelle wird bei ausreichender Berechtigung des Datenbank-Benutzers auf der Datenbank-Instanz automatisch angelegt.




