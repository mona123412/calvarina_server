# Calvarina — app-server

Server centrale delle partite: tiene lo stato di gioco, parla in tempo reale con i telefoni,
salva tutto in SQLite e serve le pagine web (lobby, dashboard, impostazioni, game).
Gira su Windows, Linux e Raspberry Pi.

## Avvio

```bash
cd src/Calvarina.Server
dotnet run
```

Il server ascolta su `http://0.0.0.0:5080` (porta configurabile in `appsettings.json` → `Urls`).
Dai telefoni si inserisce l'IP del PC/Raspberry (es. `192.168.1.10`, la porta 5080 è quella predefinita).

### Raspberry Pi

```bash
dotnet publish src/Calvarina.Server -c Release -r linux-arm64 --self-contained -o publish
```

Per il lettore NFC USB serve il servizio PC/SC: `sudo apt install pcscd libpcsclite1 && sudo systemctl enable --now pcscd`.

#### Spegnere il Raspberry dalle impostazioni

Quando il server gira su un Raspberry Pi, nella pagina **Impostazioni** compare il pulsante
"Spegni il Raspberry" (chiede la password attuale e non funziona a partita in corso).
Su Windows e sugli altri PC il pulsante non compare.

Il server deve poter eseguire `/sbin/shutdown`:
- se gira come `root` (es. servizio systemd senza `User=`) funziona già;
- se gira con un utente normale, dagli il permesso solo per quel comando, senza password
  (al posto di `pi` metti l'utente che avvia il server):

```bash
echo 'pi ALL=(root) NOPASSWD: /sbin/shutdown' | sudo tee /etc/sudoers.d/calvarina-shutdown
sudo chmod 440 /etc/sudoers.d/calvarina-shutdown
```

Sul Raspberry Pi OS l'utente creato all'installazione di solito ha già sudo senza password,
quindi spesso non serve fare nulla. Se manca il permesso, la pagina lo dice.

## Progetti

| Progetto | Cosa fa |
|---|---|
| `Calvarina.Contracts` | DTO, enum e messaggi realtime condivisi con l'app telefono |
| `Calvarina.Nfc.Protocol` | Protocollo NFC (APDU, NDEF, formato UID) condiviso con l'app telefono |
| `Calvarina.Domain` | Motore di gioco puro: fasi, timer, squadre, dispositivi, carte, modalità |
| `Calvarina.Data` | Database SQLite (EF Core): squadre, carte, impostazioni, password, storico, statistiche |
| `Calvarina.Security` | Hash password Argon2id, sessioni admin, limite tentativi, biglietti pagina game |
| `Calvarina.Realtime` | WebSocket: connessioni, broadcast, risposta ai ping di sincronizzazione orologio |
| `Calvarina.NfcReader` | Lettore NFC USB (PC/SC), opzionale |
| `Calvarina.HostControl` | Controllo del dispositivo del server: spegnimento del Raspberry Pi |
| `Calvarina.Server.Api` | Endpoint HTTP, gestione messaggi dei telefoni, collegamento tra i pezzi |
| `Calvarina.Server` | Eseguibile + pagine web (`wwwroot`: HTML, CSS e JS separati) |

### Aggiungere una modalità di gioco

1. valore nuovo in `Contracts/Enums/GameMode.cs` (+ eventuali impostazioni in `Contracts/Settings`);
2. classe che estende `GameModeBase` in `Domain/Modes/<Nome>/`;
3. una riga in `Domain/Modes/GameModeFactory.cs`;
4. opzioni in `wwwroot/dashboard.html` + `js/dashboard/mode-settings.js` e pannello nell'app telefono.

## Come funziona l'inizio sincronizzato

Ogni client sincronizza il proprio orologio con quello del server (ping in stile NTP, mediana dei
campioni con meno ritardo). Quando tutti sono pronti il server annuncia **l'istante esatto** di inizio
(ora attuale + conto alla rovescia): ogni telefono aspetta quell'istante con il proprio orologio
sincronizzato e parte da solo, senza dipendere da quando gli arriva il messaggio.
Lo stesso vale per la fine a tempo.

## Sicurezza

- Password admin salvata solo come hash **Argon2id** (19 MiB, 2 iterazioni, sale casuale).
- Dashboard e impostazioni formano una "bolla": la sessione (cookie HttpOnly) vale finché non si
  torna alla lobby, che la chiude.
- Dopo 5 password sbagliate dallo stesso indirizzo l'attesa cresce fino a 15 minuti.
- La pagina game richiede un biglietto valido solo per la partita in corso, rilasciato a:
  dashboard con sessione admin, oppure lobby **aperta sul dispositivo del server** o su un browser
  autorizzato dall'admin ("Console di gioco" in dashboard).
- I codici delle bandiere/bomba senza NFC sono visibili solo in dashboard, mai ai telefoni.
