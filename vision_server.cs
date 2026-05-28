using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

class VisionServer
{
    // ====== НАСТРОЙКИ ======
    const string SERVER_IP   = "192.168.0.10";
    const int    SERVER_PORT = 10000;

    // ====== 4 ТОЧКИ ======
    // X — вдоль линии, Y — поперёк, A — угол
    // Измени значения под свою задачу
    static readonly (int x, int y, int a, int attr, int id)[] Points =
    {
        (100, -50, 0, 0, 0),
        (200, -50, 0, 0, 0),
        (200,  50, 0, 0, 0),
        (100,  50, 0, 0, 0),
    };

    static string MakeFrame()
    {
        var sb = new StringBuilder();
        sb.Append("Image\r\n");
        foreach (var p in Points)
            sb.AppendFormat("[X:{0};Y:{1};A:{2};ATTR:{3};ID:{4}]\r\n",
                            p.x, p.y, p.a, p.attr, p.id);
        sb.Append("Done\r\n");
        sb.Append("\r\n"); // обязательный дополнительный перенос
        return sb.ToString();
    }

    static void Main()
    {
        string frame = MakeFrame();

        Console.WriteLine("=== Vision Server (заглушка вместо камеры) ===");
        Console.WriteLine("IP:   {0}", SERVER_IP);
        Console.WriteLine("Port: {0}", SERVER_PORT);
        Console.WriteLine("\nОтправляю при каждом триггере:");
        Console.WriteLine(frame);

        TcpListener listener;
        try
        {
            listener = new TcpListener(IPAddress.Parse(SERVER_IP), SERVER_PORT);
            listener.Start();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Не удалось запустить сервер: {0}", ex.Message);
            Console.WriteLine("Проверь что IP {0} назначен сетевой карте.", SERVER_IP);
            Console.ReadKey();
            return;
        }

        Console.WriteLine("Сервер запущен. Жду подключения робота...");
        Console.WriteLine("(Ctrl+C для выхода)\n");

        while (true)
        {
            TcpClient client;
            try { client = listener.AcceptTcpClient(); }
            catch { break; }

            Console.WriteLine("[{0}] Робот подключился: {1}",
                              DateTime.Now.ToLongTimeString(),
                              client.Client.RemoteEndPoint);
            try
            {
                var stream = client.GetStream();

                // Читаем триггер от робота (может быть пустым — не страшно)
                stream.ReadTimeout = 300;
                try
                {
                    byte[] buf = new byte[256];
                    int n = stream.Read(buf, 0, buf.Length);
                    if (n > 0)
                        Console.WriteLine("  Триггер: {0}",
                            Encoding.ASCII.GetString(buf, 0, n).Trim());
                }
                catch { /* таймаут — триггера нет, просто отвечаем */ }

                // Отправляем кадр с координатами
                byte[] data = Encoding.ASCII.GetBytes(frame);
                stream.Write(data, 0, data.Length);
                Console.WriteLine("  Координаты отправлены ({0} точек)\n", Points.Length);
            }
            catch (Exception ex)
            {
                Console.WriteLine("  Ошибка: {0}\n", ex.Message);
            }
            finally
            {
                client.Close();
            }
        }
    }
}
