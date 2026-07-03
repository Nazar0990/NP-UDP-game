using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

class RpsUdpServer
{
    const int Port = 9000;
    const int Rounds = 5;

    UdpClient server = new UdpClient(Port);

    IPEndPoint p1, p2;
    int s1 = 0, s2 = 0;

    static void Main() => new RpsUdpServer().Run();

    void Run()
    {
        server.Client.ReceiveTimeout = 15000;

        WaitPlayers();

        SendAll($"START|{Rounds}");

        for (int r = 1; r <= Rounds; r++)
            Play(r);

        string winner = s1 == s2 ? "DRAW" : (s1 > s2 ? "P1" : "P2");

        SendAll($"GAME|{s1}|{s2}|{winner}");
        SendAll("EXIT");

        server.Close();
    }

    void WaitPlayers()
    {
        while (p1 == null || p2 == null)
        {
            IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);

            try
            {
                string msg = Recv(ref ep);

                if (msg.StartsWith("HELLO"))
                {
                    if (p1 == null)
                    {
                        p1 = ep;
                        Send("YOU|1", p1);
                    }
                    else if (p2 == null && !Same(ep, p1))
                    {
                        p2 = ep;
                        Send("YOU|2", p2);
                    }
                }
            }
            catch { }
        }
    }

    void Play(int r)
    {
        SendAll($"ROUND|{r}");

        string m1 = null, m2 = null;

        while (m1 == null || m2 == null)
        {
            IPEndPoint ep = new IPEndPoint(IPAddress.Any, 0);
            string msg = Recv(ref ep);

            var p = msg.Split('|');
            if (p[0] != "MOVE") continue;

            int id = int.Parse(p[1]);
            int round = int.Parse(p[2]);
            string move = p[3];

            if (round != r) continue;

            if (id == 1 && Same(ep, p1)) m1 = move;
            if (id == 2 && Same(ep, p2)) m2 = move;
        }

        string res = Winner(m1, m2);

        if (res == "P1") s1++;
        if (res == "P2") s2++;

        SendAll($"RES|{r}|{m1}|{m2}|{res}|{s1}|{s2}");
    }

    string Winner(string a, string b)
    {
        if (a == b) return "DRAW";

        if (a == "ROCK" && b == "SCISSORS") return "P1";
        if (a == "SCISSORS" && b == "PAPER") return "P1";
        if (a == "PAPER" && b == "ROCK") return "P1";

        return "P2";
    }

    void SendAll(string msg)
    {
        if (p1 != null) Send(msg, p1);
        if (p2 != null) Send(msg, p2);
    }

    void Send(string msg, IPEndPoint ep)
    {
        byte[] d = Encoding.UTF8.GetBytes(msg);
        server.Send(d, d.Length, ep);
    }

    string Recv(ref IPEndPoint ep)
    {
        byte[] d = server.Receive(ref ep);
        return Encoding.UTF8.GetString(d);
    }

    bool Same(IPEndPoint a, IPEndPoint b)
        => a.Address.Equals(b.Address) && a.Port == b.Port;
}