using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Collections.Generic;

class Program
{
    static TcpClient client;
    static NetworkStream stream;
    static string userName = "";
    static string password = "";
    static string myColor = "";
    static string partnerName = "";
    static List<string> chatHistory = new List<string>();
    
    static void Main()
    {
        Console.Title = "💬 ЧАТ КЛИЕНТ";
        Console.OutputEncoding = Encoding.UTF8;
        
        ShowWelcome();
        
        if (!Register())
            return;
            
        if (!ConnectToServer())
            return;
            
        WaitForPartnerInfo();
        
        StartChat();
    }
    
    static void ShowWelcome()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("========================================");
        Console.WriteLine("        ДОБРО ПОЖАЛОВАТЬ В ЧАТ         ");
        Console.WriteLine("========================================");
        Console.ResetColor();
        Console.WriteLine();
    }
    
    static bool Register()
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("========================================");
        Console.WriteLine("           АВТОРИЗАЦИЯ                 ");
        Console.WriteLine("========================================");
        Console.ResetColor();
        Console.WriteLine();
        
        Console.Write("Введите имя пользователя: ");
        userName = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(userName) || userName.Length < 3)
        {
            Console.WriteLine("Имя должно быть не менее 3 символов");
            return false;
        }
        
        Console.Write("Введите пароль: ");
        password = Console.ReadLine();
        
        if (string.IsNullOrWhiteSpace(password) || password.Length < 4)
        {
            Console.WriteLine("Пароль должен быть не менее 4 символов");
            return false;
        }
        
        Console.WriteLine("\nВыберите цвет имени:");
        Console.WriteLine("1. 🔵 Синий");
        Console.WriteLine("2. 🟢 Зеленый");
        Console.WriteLine("3. 🔴 Красный");
        Console.WriteLine("4. 🟡 Желтый");
        Console.WriteLine("5. 🟣 Фиолетовый");
        Console.Write("Ваш выбор (1-5): ");
        
        string choice = Console.ReadLine();
        myColor = choice switch
        {
            "1" => "Blue",
            "2" => "Green",
            "3" => "Red",
            "4" => "Yellow",
            "5" => "Magenta",
            _ => "White"
        };
        
        Console.ForegroundColor = GetConsoleColor(myColor);
        Console.WriteLine($"\n✅ Вы зарегистрированы как: {userName}");
        Console.ResetColor();
        Console.WriteLine("Нажмите Enter для подключения...");
        Console.ReadLine();
        
        return true;
    }
    
    static bool ConnectToServer()
    {
        try
        {
            Console.Clear();
            Console.WriteLine("🔌 Подключаемся к серверу...");
            
            client = new TcpClient();
            client.Connect("127.0.0.1", 24242);
            stream = client.GetStream();
            
            string data = $"{userName}:{password}:{myColor}";
            byte[] bytes = Encoding.UTF8.GetBytes(data);
            stream.Write(bytes, 0, bytes.Length);
            
            byte[] buffer = new byte[1024];
            int received = stream.Read(buffer, 0, buffer.Length);
            string response = Encoding.UTF8.GetString(buffer, 0, received);
            
            if (response.StartsWith("SUCCESS"))
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("✅ " + response.Substring(8));
                Console.ResetColor();
                Thread.Sleep(1000);
                return true;
            }
            else if (response.StartsWith("WAIT"))
            {
                Console.WriteLine("⏳ " + response.Substring(5));
                return true;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("❌ " + response.Substring(6));
                Console.ResetColor();
                Console.WriteLine("Нажмите Enter...");
                Console.ReadLine();
                return false;
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"❌ Ошибка подключения: {ex.Message}");
            Console.WriteLine("Убедитесь, что сервер запущен!");
            Console.ResetColor();
            Console.WriteLine("Нажмите Enter...");
            Console.ReadLine();
            return false;
        }
    }
    
    static void WaitForPartnerInfo()
    {
        Console.WriteLine("\n⏳ Ожидаем собеседника...");
        
        byte[] buffer = new byte[1024];
        
        try
        {
            int received = stream.Read(buffer, 0, buffer.Length);
            string partnerInfo = Encoding.UTF8.GetString(buffer, 0, received);
            
            if (partnerInfo.Contains("|"))
            {
                string[] parts = partnerInfo.Split('|');
                foreach (string part in parts)
                {
                    if (part.StartsWith("PARTNER:"))
                    {
                        partnerName = part.Substring(8);
                    }
                    else if (part.StartsWith("HISTORY:"))
                    {
                        string historyMessage = part.Substring(8);
                        chatHistory.Add(historyMessage);
                    }
                }
                
                if (!string.IsNullOrEmpty(partnerName))
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"\n🎉 Ваш собеседник: {partnerName}");
                    Console.ResetColor();
                    
                    if (chatHistory.Count > 0)
                    {
                        Console.WriteLine("\n📖 История переписки:");
                        Console.WriteLine("----------------------");
                        foreach (string msg in chatHistory)
                        {
                            Console.WriteLine(msg);
                        }
                        Console.WriteLine("----------------------");
                    }
                    
                    Console.WriteLine("💬 Начинайте общение!");
                    Thread.Sleep(2000);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }
    }
    
    static void StartChat()
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("========================================");
        Console.WriteLine("           ЧАТ НАЧАЛСЯ!               ");
        Console.WriteLine("========================================");
        Console.ResetColor();
        Console.WriteLine();
        
        Console.ForegroundColor = GetConsoleColor(myColor);
        Console.WriteLine($"ВЫ: {userName}");
        Console.ResetColor();
        
        Console.WriteLine($"СОБЕСЕДНИК: {partnerName}");
        Console.WriteLine();
        Console.WriteLine("========================================");
        Console.WriteLine("Пишите сообщения и нажимайте Enter");
        Console.WriteLine("Для выхода введите /exit");
        Console.WriteLine("========================================");
        Console.WriteLine();
        
        Thread receiver = new Thread(ReceiveMessages);
        receiver.IsBackground = true;
        receiver.Start();
        
        while (client.Connected)
        {
            Console.ForegroundColor = GetConsoleColor(myColor);
            Console.Write($"{userName} > ");
            Console.ResetColor();
            
            string message = Console.ReadLine();
            
            if (message == "/exit")
            {
                byte[] bytes = Encoding.UTF8.GetBytes("EXIT");
                stream.Write(bytes, 0, bytes.Length);
                break;
            }
            
            if (!string.IsNullOrWhiteSpace(message))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(message);
                stream.Write(bytes, 0, bytes.Length);
            }
        }
        
        Console.WriteLine("\n👋 Чат завершен. Нажмите любую клавишу...");
        Console.ReadKey();
    }
    
    static void ReceiveMessages()
    {
        byte[] buffer = new byte[1024];
        
        try
        {
            while (client.Connected)
            {
                if (stream.DataAvailable)
                {
                    int bytes = stream.Read(buffer, 0, buffer.Length);
                    string message = Encoding.UTF8.GetString(buffer, 0, bytes);
                    
                    if (message.StartsWith("MSG:"))
                    {
                        string[] parts = message.Split(':');
                        if (parts.Length >= 3)
                        {
                            string sender = parts[1];
                            string msg = parts[2];
                            
                            Console.ForegroundColor = ConsoleColor.Gray;
                            Console.WriteLine($"\n{sender}: {msg}");
                            Console.ResetColor();
                            
                            Console.ForegroundColor = GetConsoleColor(myColor);
                            Console.Write($"{userName} > ");
                            Console.ResetColor();
                        }
                    }
                    else if (message == "PARTNER_DISCONNECTED")
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine("\n❌ Собеседник отключился");
                        Console.ResetColor();
                        break;
                    }
                    else if (message.StartsWith("HISTORY:"))
                    {
                    }
                }
                Thread.Sleep(100);
            }
        }
        catch
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n🔌 Соединение разорвано");
            Console.ResetColor();
        }
    }
    
    static ConsoleColor GetConsoleColor(string colorName)
    {
        if (Enum.TryParse<ConsoleColor>(colorName, out ConsoleColor color))
        {
            return color;
        }
        return ConsoleColor.White;
    }
}