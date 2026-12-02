using System;
using System.IO;
using System.Text;
using System.Net.Sockets;

namespace TransferMarket
{
    internal class Program
    {
        // static = esistono una volta sola e le vedono tutti i metodi
        static TcpClient client;       // il "telefono" (la connessione)
        static StreamWriter writer;    // la "bocca": per parlare al server
        static StreamReader reader;    // l'"orecchio": per ascoltare il server

        static void Main(string[] args)
        {
            string scelta = "";

            // ! = NON -> "se NON sono riuscito a collegarmi, esco"
            if (!ConnettiAlServer())
            {
                Console.ReadKey();
                return;
            }

            // Il menu si ripete finché l'utente non sceglie "Esci" (il 6)
            while (scelta != "6")
            {
                Console.Clear();

                Console.WriteLine("================================");
                Console.WriteLine("       TRANSFER MARKET");
                Console.WriteLine("================================");

                Console.WriteLine("1. Visualizza giocatori");
                Console.WriteLine("2. Acquista giocatore");
                Console.WriteLine("3. Visualizza budget");
                Console.WriteLine("4. Cedi giocatori");
                Console.WriteLine("5. Visualizza la tua squadra");
                Console.WriteLine("6. Esci dal programma");
                Console.WriteLine();

                Console.Write("Seleziona un'opzione: ");
                scelta = Console.ReadLine();

                // Lo switch "smista" la scelta verso il metodo giusto
                switch (scelta)
                {
                    case "1":
                        Console.Clear();
                        VisualizzaGiocatori();   // ha già dentro il "Premi 0", niente ReadKey
                        break;

                    case "2":
                        Console.Clear();
                        AcquistaGiocatore();
                        Console.ReadKey();       // aspetta un tasto, così si legge la risposta
                        break;

                    case "3":
                        Console.Clear();
                        VisualizzaBudget();
                        Console.ReadKey();
                        break;

                    case "4":
                        Console.Clear();
                        CediGiocatore();
                        Console.ReadKey();
                        break;

                    case "5":
                        Console.Clear();
                        VisualizzaTeam();        // ha già dentro il "Premi 0", niente ReadKey
                        break;

                    case "6":
                        Console.WriteLine("Uscita dal Transfer Market...");
                        client.Close();
                        break;

                    default:
                        Console.WriteLine("Opzione non valida");
                        Console.ReadKey();
                        break;
                }
            }
        }

        static void VisualizzaGiocatori()
        {
            Console.WriteLine("GIOCATORI DISPONIBILI NEL MERCATO");
            Console.WriteLine();

            string risposta = InviaComando("LISTA");

            Console.WriteLine(risposta);

            Console.WriteLine();
            Console.WriteLine("Premi 0 per tornare indietro");

            // ReadKey(true) aspetta un tasto senza mostrarlo; KeyChar = il carattere premuto
            // Il ciclo è vuoto: resta fermo finché non premi '0'
            while (Console.ReadKey(true).KeyChar != '0')
            {
            }
        }

        static void AcquistaGiocatore()
        {
            Console.WriteLine("ACQUISTA GIOCATORE");
            Console.WriteLine();

            Console.Write("Inserisci il nome del giocatore: ");
            string nome = Console.ReadLine();

            if (nome == "")
            {
                Console.WriteLine("Nome non valido.");
                return;
            }

            // Lo spazio dopo ACQUISTA serve: "ACQUISTA " + "Rossi" = "ACQUISTA Rossi"
            string risposta = InviaComando("ACQUISTA " + nome);

            Console.WriteLine();
            Console.WriteLine(risposta);
        }

        static void VisualizzaBudget()
        {
            Console.WriteLine("BUDGET DISPONIBILE");
            Console.WriteLine();

            string risposta = InviaComando("BUDGET");

            Console.WriteLine(risposta);
        }

        static void CediGiocatore()
        {
            Console.WriteLine("CEDI GIOCATORE");
            Console.WriteLine();

            Console.Write("Inserisci il nome del giocatore: ");
            string nome = Console.ReadLine();

            if (nome == "")
            {
                Console.WriteLine("Nome non valido.");
                return;
            }

            string risposta = InviaComando("CEDI " + nome);

            Console.WriteLine();
            Console.WriteLine(risposta);
        }

        static void VisualizzaTeam()
        {
            Console.WriteLine("LA TUA SQUADRA");
            Console.WriteLine();

            // La parola "SQUADRA" deve essere IDENTICA a quella controllata nel server
            string risposta = InviaComando("SQUADRA");

            Console.WriteLine(risposta);

            Console.WriteLine();
            Console.WriteLine("Premi 0 per tornare indietro");

            while (Console.ReadKey(true).KeyChar != '0')
            {
            }
        }

        static bool ConnettiAlServer()
        {
            // try/catch = "rete di sicurezza": se il server è spento non crasha
            try
            {
                client = new TcpClient();

                // 127.0.0.1 = "questo stesso computer"; 5000 = la porta del server
                client.Connect("127.0.0.1", 5000);

                // Il "tubo" dove viaggiano i messaggi
                NetworkStream stream = client.GetStream();

                writer = new StreamWriter(stream, Encoding.UTF8)
                {
                    // Spedisce SUBITO ogni messaggio: senza, il server potrebbe non riceverlo mai
                    AutoFlush = true
                };

                reader = new StreamReader(stream, Encoding.UTF8);

                Console.WriteLine("Connessione riuscita!");

                return true;
            }
            catch (Exception)
            {
                Console.WriteLine("Errore: impossibile collegarsi al server.");
                return false;
            }
        }

        // Il cuore del client: ogni funzione passa da qui
        static string InviaComando(string comando)
        {
            writer.WriteLine(comando);    // 1) PARLA: manda il comando al server

            return reader.ReadLine();     // 2) ASCOLTA: aspetta UNA riga di risposta
        }
    }
}