using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Text;
using System.Threading;

class Program
{
    // Lo "scaffale" del mercato: UNA sola lista, condivisa da tutti i client
    static List<Giocatore> giocatori = new List<Giocatore>();

    // Percorso RELATIVO: cerca il file nella stessa cartella del programma (.exe)
    // Così funziona su qualsiasi computer, non solo sul mio
    static string percorsoFile = "giocatori.txt";

    static void Main(string[] args)
    {
        CaricaGiocatori();

        // TcpListener = chi ASPETTA le connessioni (il client invece usa TcpClient)
        // IPAddress.Any = accetta connessioni da qualsiasi indirizzo
        // 5000 = la porta, deve essere UGUALE a quella del client
        TcpListener server = new TcpListener(IPAddress.Any, 5000);

        server.Start();

        Console.WriteLine("==============================");
        Console.WriteLine("      TRANSFER MARKET");
        Console.WriteLine("==============================");
        Console.WriteLine("Server avviato sulla porta 5000");

        // Ciclo infinito: il server resta sempre acceso ad aspettare client
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("In attesa di un client...");

            // Il programma si FERMA su questa riga finché un client non si collega
            TcpClient client = server.AcceptTcpClient();

            Console.WriteLine("Nuovo client connesso!");

            // Crea un thread (un "commesso") dedicato a QUESTO client.
            // () => GestisciClient(client) = "il lavoro che il thread deve fare"
            // Così il Main torna subito su AcceptTcpClient ad aspettare il prossimo client
            Thread thread = new Thread(() => GestisciClient(client));

            thread.Start();
        }
    }

    static void CaricaGiocatori()
    {
        giocatori.Clear();

        // Dichiarata FUORI dal try, altrimenti il foreach sotto non la vedrebbe
        string[] righe;

        // Se il file non esiste il server non crasha: stampa l'errore e parte col mercato vuoto
        try
        {
            // Legge tutto il file: ogni riga finisce in una casella dell'array
            righe = File.ReadAllLines(percorsoFile);
        }
        catch (Exception)
        {
            Console.WriteLine("Errore: file " + percorsoFile + " non trovato.");
            return;
        }

        foreach (string riga in righe)
        {
            // Salta le righe vuote
            if (riga.Trim() == "")
            {
                continue;
            }

            // Split = "forbici": taglia la riga a ogni ';'
            // "Rossi;Attaccante;50000000" -> dati[0]="Rossi", dati[1]="Attaccante", dati[2]="50000000"
            string[] dati = riga.Split(';');

            // Se la riga non ha 3 pezzi (nome;ruolo;prezzo) la salto
            // Questo evita l'errore IndexOutOfRangeException
            if (dati.Length < 3)
            {
                Console.WriteLine("Riga non valida (salto): " + riga);
                continue;
            }

            string nome = dati[0];
            string ruolo = dati[1];

            // Parse = trasforma il TESTO "50000000" nel NUMERO 50000000
            decimal prezzo = decimal.Parse(dati[2]);

            giocatori.Add(new Giocatore(nome, ruolo, prezzo));
        }

        Console.WriteLine("Giocatori caricati: " + giocatori.Count);
    }

    static void GestisciClient(TcpClient client)
    {
        // Variabili LOCALI: ogni client (ogni thread) ha il SUO budget e la SUA squadra
        // La 'm' finale dice a C# che il numero è un decimal
        decimal budget = 1500000000m;

        List<Giocatore> squadra = new List<Giocatore>();

        // Lo stream è il "tubo" in cui viaggiano i messaggi
        NetworkStream stream = client.GetStream();

        StreamReader reader = new StreamReader(stream, Encoding.UTF8);   // "orecchio": per ascoltare
        StreamWriter writer = new StreamWriter(stream, Encoding.UTF8);   // "bocca": per rispondere

        // Spedisce SUBITO ogni risposta, senza aspettare che il buffer sia pieno
        writer.AutoFlush = true;

        string richiesta;

        // 1) legge una riga dal client  2) la mette in 'richiesta'  3) controlla che non sia null
        // ReadLine restituisce null quando il client si DISCONNETTE -> il ciclo finisce
        while ((richiesta = reader.ReadLine()) != null)
        {
            string risposta = "";

            Console.WriteLine("Richiesta: " + richiesta);

            if (richiesta == "LISTA")
            {
                risposta = VisualizzaGiocatori();
            }
            else if (richiesta.Trim().ToUpper() == "BUDGET")
            {
                risposta = "Budget disponibile: " + budget.ToString() + " EUR";
            }
            else if (richiesta.StartsWith("ACQUISTA "))
            {
                // "ACQUISTA " è lungo 9 caratteri (8 lettere + spazio)
                // Substring(9) prende tutto dalla posizione 9 in poi -> solo il nome
                string nome = richiesta.Substring(9).Trim();

                // ref = passo il budget VERO, non una copia, così il metodo lo può modificare
                risposta = AcquistaGiocatore(nome, squadra, ref budget);
            }
            else if (richiesta.StartsWith("CEDI "))
            {
                // "CEDI " è lungo 5 caratteri
                string nome = richiesta.Substring(5).Trim();

                risposta = CediGiocatore(nome, squadra, ref budget);
            }
            else if (richiesta == "SQUADRA")
            {
                // Passo la squadra perché vive qui dentro e l'altro metodo non la vedrebbe
                // Niente ref: la squadra la LEGGO soltanto, non la modifico
                risposta = VisualizzaTeam(squadra);
            }
            else
            {
                risposta = "Comando non riconosciuto.";
            }

            // Manda la risposta al client (sempre UNA riga, perché il client fa un solo ReadLine)
            writer.WriteLine(risposta);
        }

        // Il client se n'è andato: chiudo tutto
        reader.Close();
        writer.Close();
        client.Close();

        Console.WriteLine("Client disconnesso.");
    }

    static string VisualizzaGiocatori()
    {
        string risposta = "";

        foreach (Giocatore g in giocatori)
        {
            // += aggiunge in fondo: la frase si allunga a ogni giocatore
            risposta += g.nome + " - " +
                        g.ruolo + " - " +
                        g.prezzo + " EUR | ";
        }

        // Toglie lo spazio e la '|' rimasti alla fine della frase
        return risposta.TrimEnd(' ', '|');
    }

    static string AcquistaGiocatore(string nome, List<Giocatore> squadra, ref decimal budget)
    {
        for (int i = 0; i < giocatori.Count; i++)
        {
            Giocatore g = giocatori[i];

            // ToLower su tutti e due: così "ROSSI", "rossi" e "Rossi" sono uguali
            if (g.nome.ToLower() == nome.ToLower())
            {
                // Controllo PRIMA di comprare: se non basta, return esce subito
                if (budget < g.prezzo)
                {
                    return "ERRORE: budget insufficiente.";
                }

                budget = budget - g.prezzo;   // pago

                squadra.Add(g);               // lo metto nella mia squadra
                giocatori.Remove(g);          // lo tolgo dal mercato

                return "ACQUISTO EFFETTUATO: " + g.nome +
                       " | Prezzo: " + g.prezzo +
                       " EUR | Budget residuo: " + budget + " EUR";
            }
        }

        // Se arrivo qui, il for è finito senza trovare il nome
        return "ERRORE: giocatore non trovato.";
    }

    static string CediGiocatore(string nome, List<Giocatore> squadra, ref decimal budget)
    {
        // Cerco nella SQUADRA (posso cedere solo i giocatori che ho)
        for (int i = 0; i < squadra.Count; i++)
        {
            Giocatore g = squadra[i];

            if (g.nome.ToLower() == nome.ToLower())
            {
                // ridò i soldi al budget
                budget = budget + g.prezzo;

                // lo tolgo dalla squadra (RemoveAt = togli quello in posizione i)
                squadra.RemoveAt(i);

                // lo rimetto sul mercato
                giocatori.Add(g);

                return "CESSIONE EFFETTUATA: " + g.nome +
                       " | Incassato: " + g.prezzo +
                       " EUR | Budget residuo: " + budget + " EUR";
            }
        }

        return "ERRORE: giocatore non presente nella tua squadra.";
    }

    static string VisualizzaTeam(List<Giocatore> squadra)
    {
        // Se la squadra è vuota rispondo subito: inutile fare il foreach
        if (squadra.Count == 0)
        {
            return "Squadra vuota. Acquista almeno 1 giocatore";
        }

        string risposta = "";

        // Scorro la SQUADRA del client, non 'giocatori' (che sono quelli in vendita)
        foreach (Giocatore g in squadra)
        {
            risposta += g.nome + " - " +
                        g.ruolo + " - " +
                        g.prezzo + " EUR | ";
        }

        return risposta.TrimEnd(' ', '|');
    }
}

// Lo "stampo" di un giocatore: ogni giocatore ha nome, ruolo e prezzo
class Giocatore
{
    public string nome;
    public string ruolo;
    public decimal prezzo;

    // Due costruttori con lo stesso nome (overload):
    // C# sceglie quale usare in base a cosa gli passo

    // Questo riceve il prezzo come TESTO e lo converte
    public Giocatore(string nome, string ruolo, string prezzo)
    {
        // this.nome = il nome DEL GIOCATORE; nome = quello che mi arriva da fuori
        this.nome = nome;
        this.ruolo = ruolo;
        this.prezzo = decimal.Parse(prezzo);
    }

    // Questo riceve il prezzo già come NUMERO (è quello usato in CaricaGiocatori)
    public Giocatore(string nome, string ruolo, decimal prezzo)
    {
        this.nome = nome;
        this.ruolo = ruolo;
        this.prezzo = prezzo;
    }
}