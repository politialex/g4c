# G4C Unity

Primo incremento di BIT-81. Il nucleo C# gestisce mano, turni, anteprima, cattura base, punteggio e fine della partita 4×4. L’avversario sceglie la mossa con più catture immediate, con spareggio per ordine di mano e di cella. Per ricominciare si crea una nuova istanza di `Match` con due mazzi ordinati. Aprire `Assets/Scenes/Match.unity` nell’Editor e premere Play. Scegliere una carta, toccare una casella libera, poi confermare o annullare l’anteprima. Il risultato e il riavvio compaiono a fine partita.

## Verifica fuori dall’Editor

Dalla radice del repo, con Node.js e .NET SDK 8:

```sh
node Unity/Tests/web-parity.cjs > /tmp/g4c-web-parity.txt
dotnet run --project Unity/Tests/G4C.Parity.csproj -- /tmp/g4c-web-parity.txt
```

Il generatore usa il motore di `index.html` con la sola cattura base. Il test confronta ogni mossa, proprietà delle celle, catture, punteggio e fine partita. Un secondo test completa una partita contro l’avversario minimale in C#.

Il progetto è predisposto per Unity 6.0 in questa cartella. La compilazione .NET verifica il nucleo condiviso. L’importazione in Unity Editor e la build su telefono richiedono una verifica dedicata.

## Collaudo e APK Android

1. Aprire il progetto in Unity Editor. Caricare `Assets/Scenes/Match.unity`, premere Play e completare una partita. Controllare che annullare l’anteprima conservi mano e punteggio, che la conferma aggiorni proprietà e turno, e che il riavvio azzeri il tabellone.
2. Con Android Build Support, SDK, NDK e OpenJDK disponibili, selezionare Android in Build Profiles e verificare che `Match.unity` sia l’unica scena abilitata. In Player Settings scegliere Portrait come orientamento predefinito. Lasciare disattivato Build App Bundle e usare Build per generare l’APK di test fuori dal repository.
3. Installare l’APK su un dispositivo Android autorizzato. Ripetere la partita in verticale con input touch. Annotare modello, versione Android, commit e risultati di anteprima, annullamento, cattura, punteggio e riavvio.
