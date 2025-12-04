using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

class Program
{
    class User
    {
        public string Name { get; set; }
        public string Password { get; set; }
        public string Color { get; set; }
        public TcpClient Client { get; set; }
    }

    static List<User> users = new List<User>();
    static List<User> connectedUsers = new List<User>();
    static string usersFile = "";
    static string chatHistoryFile = "";

    static void Main()
    {
        Console.Title = "🟢 ЧАТ СЕРВЕР - ДИАГНОСТИКА";

        string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
        string exeDir = Path.GetDirectoryName(exePath);
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("=== ИНФОРМАЦИЯ О ПУТЯХ ===");
        Console.WriteLine($"1. EXE файл: {exePath}");
        Console.WriteLine($"2. Папка EXE: {exeDir}");
        Console.WriteLine($"3. Текущая папка: {Environment.CurrentDirectory}");
        Console.ResetColor();

        Console.WriteLine("\n=== ПРОБУЕМ СОЗДАТЬ ФАЙЛЫ ===");

        usersFile = Path.Combine(exeDir, "users.txt");
        chatHistoryFile = Path.Combine(exeDir, "chat_history.txt");
        Console.WriteLine($"Вариант 1 (рядом с EXE):");
        Console.WriteLine($"  users.txt: {usersFile}");
        Console.WriteLine($"  chat_history.txt: {chatHistoryFile}");

        try
        {
            File.WriteAllText(usersFile, "# Файл создан для теста\n");
            Console.WriteLine("  ✅ Файл users.txt создан!");
            File.Delete(usersFile);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  ❌ Ошибка: {ex.Message}");
        }
        usersFile = Path.Combine(Environment.CurrentDirectory, "users.txt");
        chatHistoryFile = Path.Combine(Environment.CurrentDirectory, "chat_history.txt");
        Console.WriteLine($"\nВариант 2 (текущая папка):");
        Console.WriteLine($"  users.txt: {usersFile}");
        Console.WriteLine($"  chat_history.txt: {chatHistoryFile}");

        string docsPath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string chatFolder = Path.Combine(docsPath, "ChatServer");
        Directory.CreateDirectory(chatFolder);

        usersFile = Path.Combine(chatFolder, "users.txt");
        chatHistoryFile = Path.Combine(chatFolder, "chat_history.txt");
        Console.WriteLine($"\nВариант 3 (в Документах):");
        Console.WriteLine($"  users.txt: {usersFile}");
        Console.WriteLine($"  chat_history.txt: {chatHistoryFile}");

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"\n✅ Файлы будут сохранены в: {chatFolder}");
        Console.ResetColor();

        try
        {
            File.WriteAllText(usersFile, "# Файл пользователей\n");
            File.WriteAllText(chatHistoryFile, "# История чатов\n");
            Console.WriteLine("✅ Тестовые файлы созданы!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Ошибка создания файлов: {ex.Message}");
        }

        Console.WriteLine("\n=== ЗАГРУЗКА ДАННЫХ ===");
        LoadUsers();
        LoadChatHistory();

        Console.WriteLine($"👤 Пользователей: {users.Count}");
        Console.WriteLine($"💬 История чатов: загружена");

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("\n=== ЗАПУСК СЕРВЕРА ===");
        Console.WriteLine("📍 Порт: 24242");
        Console.WriteLine("⏳ Ожидаем подключения...");
        Console.ResetColor();

        TcpListener server = new TcpListener(IPAddress.Any, 24242);
        server.Start();

        while (true)
        {
            try
            {
                TcpClient client = server.AcceptTcpClient();
                Console.WriteLine("🔌 Новое подключение!");

                Thread thread = new Thread(() => HandleClient(client));
                thread.Start();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }
    }

    static void HandleClient(TcpClient client)
    {
        User currentUser = null;

        try
        {
            NetworkStream stream = client.GetStream();
            byte[] buffer = new byte[1024];

            int bytes = stream.Read(buffer, 0, buffer.Length);
            string data = Encoding.UTF8.GetString(buffer, 0, bytes);
            Console.WriteLine($"📥 Получено: {data}");

            string[] parts = data.Split(':');
            if (parts.Length < 3)
            {
                SendToClient(client, "ERROR:Неверный формат");
                client.Close();
                return;
            }

            string name = parts[0];
            string password = parts[1];
            string color = parts[2];

            User existingUser = users.FirstOrDefault(u => u.Name == name);

            if (existingUser != null)
            {
                if (existingUser.Password != password)
                {
                    SendToClient(client, "ERROR:Неверный пароль");
                    client.Close();
                    return;
                }
                currentUser = existingUser;

            }
            else
            {
                currentUser = new User { Name = name, Password = password, Color = color };
                users.Add(currentUser);
                SaveUsers();
            }

            if (connectedUsers.Any(u => u.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                SendToClient(client, "ERROR:Вы уже зашли с другого устройства!");
                client.Close();
                return;
            }

            currentUser.Client = client;
            if(connectedUsers.Any(u => u.Name == name))
            {
                SendToClient(client, "Error: уже есть в чате!");
                return;
            }
            connectedUsers.Add(currentUser);

            SendToClient(client, "SUCCESS:Добро пожаловать!");

            if (connectedUsers.Count >= 2)
            {
                StartChatBetweenUsers();
            }
            else
            {
                SendToClient(client, "WAIT:Ожидайте собеседника...");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Ошибка обработки клиента: {ex.Message}");
            client.Close();
            if (currentUser != null) connectedUsers.Remove(currentUser);
        }
    }

    static void StartChatBetweenUsers()
    {
        if (connectedUsers.Count < 2) return;

        User user1 = connectedUsers[0];
        User user2 = connectedUsers[1];

        Console.WriteLine($"💬 Чат: {user1.Name} <-> {user2.Name}");

        SendToClient(user1.Client, $"COLOR:{user2.Color}|PARTNER:{user2.Name}");
        SendToClient(user2.Client, $"COLOR:{user1.Color}|PARTNER:{user1.Name}");

        Thread thread1 = new Thread(() => HandleChat(user1, user2));
        Thread thread2 = new Thread(() => HandleChat(user2, user1));

        thread1.Start();
        thread2.Start();
    }

    static void HandleChat(User sender, User receiver)
    {
        try
        {
            NetworkStream stream = sender.Client.GetStream();
            byte[] buffer = new byte[1024];

            while (sender.Client.Connected && receiver.Client.Connected)
            {
                if (stream.DataAvailable)
                {
                    int bytes = stream.Read(buffer, 0, buffer.Length);
                    string message = Encoding.UTF8.GetString(buffer, 0, bytes);

                    if (message == "EXIT")
                    {
                        SendToClient(receiver.Client, "PARTNER_DISCONNECTED");
                        break;
                    }

                    Console.WriteLine($"{sender.Name}: {message}");

                    SaveMessageToHistory(sender.Name, receiver.Name, message);

                    SendToClient(receiver.Client, $"MSG:{sender.Name}:{message}");
                }
                Thread.Sleep(100);
            }
        }
        catch
        {
            Console.WriteLine($"Ошибка в чате с {sender.Name}");
        }
        finally
        {
            sender.Client.Close();
            connectedUsers.Remove(sender);
            Console.WriteLine($"{sender.Name} отключился");
        }
    }

    static void SaveMessageToHistory(string sender, string receiver, string message)
    {
        try
        {
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string historyEntry = $"[{timestamp}] {sender} → {receiver}: {message}";

            File.AppendAllText(chatHistoryFile, historyEntry + Environment.NewLine);
            Console.WriteLine($"💾 Сохранено в историю: {historyEntry}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Ошибка сохранения истории: {ex.Message}");
        }
    }

    static void SendToClient(TcpClient client, string message)
    {
        try
        {
            if (client.Connected)
            {
                NetworkStream stream = client.GetStream();
                byte[] data = Encoding.UTF8.GetBytes(message);
                stream.Write(data, 0, data.Length);
            }
        }
        catch { }
    }

    static void LoadUsers()
    {

        try
        {
            if (File.Exists(usersFile))
            {
                string[] lines = File.ReadAllLines(usersFile);
                foreach (string line in lines)
                {
                    if (!line.StartsWith("#") && line.Contains(':'))
                    {
                        string[] parts = line.Split(':');
                        if (parts.Length == 3)
                        {
                            users.Add(new User
                            {
                                Name = parts[0],
                                Password = parts[1],
                                Color = parts[2]
                            });
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Ошибка загрузки пользователей: {ex.Message}");
        }
    }

    static void LoadChatHistory()
    {
        try
        {
            if (File.Exists(chatHistoryFile))
            {
                string[] lines = File.ReadAllLines(chatHistoryFile);
                Console.WriteLine($"📖 Загружено {lines.Length} строк истории");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Ошибка загрузки истории: {ex.Message}");
        }
    }

    static void SaveUsers()
    {
        try
        {
            List<string> lines = new List<string>();
            lines.Add("# Формат: Имя:Пароль:Цвет");
            lines.Add("# " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

            foreach (User user in users)
            {
                lines.Add($"{user.Name}:{user.Password}:{user.Color}");
            }

            File.WriteAllLines(usersFile, lines);
            Console.WriteLine($"💾 Пользователи сохранены: {usersFile}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Ошибка сохранения пользователей: {ex.Message}");
        }
    }
}