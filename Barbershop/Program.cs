using System.Collections.Concurrent;
using System.Timers;
using System.Text; 
using System.Globalization; // для крапки в цінах і точного формату дат

namespace Barbershop
{
    internal class Program
    {
        const int Capacity = 100;
        const string Separator = ";"; // роздільник CSV для українського Excel
        static int[] ids = new int[Capacity];
        static string[] clients = new string[Capacity];
        static string[] masters = new string[Capacity];
        static int[] serviceCodes = new int[Capacity];
        static DateTime[] dates = new DateTime[Capacity];
        static int[] serviceDurations = new int[Capacity];
        static double[] prices = new double[Capacity];
        static bool[] isDone = new bool[Capacity];

        static int count = 0;
        static int nextId = 1;


        const int CatCapacity = 20;                          // максимум 20 послуг
        static int[] catIds = new int[CatCapacity];          // унікальні коди послуг (1, 2, 3...)
        static string[] catNames = new string[CatCapacity];  // назви послуг
        static bool[] catActive = new bool[CatCapacity];     // true = активна, false = вимкнена
        static int catCount = 0;                             // скільки послуг є зараз
        static int nextCatId = 1;                            // наступний код для нової послуги 


        // ЛАБОРАТОРНА 14: СУТНІСТЬ КОРИСТУВАЧІ
        const int UserCapacity = 20;
        static int[] userIds = new int[UserCapacity];
        static string[] logins = new string[UserCapacity];
        static int[] hashes = new int[UserCapacity];          // зберігає ТІЛЬКИ числовий відбиток (хеш)
        static string[] fullNames = new string[UserCapacity];
        static string[] roles = new string[UserCapacity];      // "адміністратор" або "користувач"
        static bool[] userActive = new bool[UserCapacity];
        static int userCount = 0;
        static int nextUserId = 1;
        static int currentUserIndex = -1;                     // індекс користувача, який зараз увійшов (-1 = ніхто)

        static bool hasUnsavedChanges = false; // чи змінювались дані після останнього збереження


        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.Unicode;

            LoadAll();      // виводить шляхи і піднімає дані з файлів
            SeedAdmin();    // створить admin тільки якщо файл users.txt був відсутній
            SeedServices(); // створить 3 послуги тільки якщо файл services.txt був відсутній
            Console.WriteLine("\nНатисніть будь-яку клавішу для переходу до авторизації...");
            Pause();

            double[] durations = new double[100];
            int itemsCount = 0;

            bool appRunning = true;

            while (appRunning)
            {
                // 1. ЕКРАН АВТОРИЗАЦІЇ (до входу меню недоступне!)
                currentUserIndex = -1;
                while (currentUserIndex == -1)
                {
                    Console.Clear();
                    Console.WriteLine("========================================");
                    Console.WriteLine("    СИСТЕМА УПРАВЛІННЯ БАРБЕРШОПОМ      ");
                    Console.WriteLine("========================================");
                    Console.WriteLine("1. Увійти в систему");
                    Console.WriteLine("2. Зареєструватися (новий користувач)");
                    Console.WriteLine("0. Завершити роботу програми");
                    Console.Write("\nОберіть дію: ");

                    string authChoice = Console.ReadLine() ?? "";
                    if (authChoice == "1")
                    {
                        currentUserIndex = Login();
                        Pause();
                    }
                    else if (authChoice == "2")
                    {
                        Register();
                        Pause();
                    }
                    else if (authChoice == "0")
                    {
                        AskSaveBeforeExit(); // питає про збереження при виході з програми
                        Console.WriteLine("Завершення роботи. До побачення!");
                        return;
                    }
                }

                // 2. ГОЛОВНЕ РОБОЧЕ МЕНЮ (після успішного входу)
                bool sessionRunning = true;
                while (sessionRunning)
                {
                    Console.Clear();
                    ShowMenu();
                    string choice = Console.ReadLine() ?? "";

                    switch (choice)
                    {
                        case "1": ShowAbout(); Pause(); break;
                        case "2":
                            double startTime = ReadDouble("Введіть початковий час (год): ", 0.25, 0.5);
                            double endTime = ReadDouble("Введіть кінцевий час (год): ", 1, 4);
                            double step = ReadDouble("Введіть крок (год): ", 0.1, 1);
                            ShowCostTable(startTime, endTime, step);
                            Pause();
                            break;
                        case "3":
                            if (CheckAdmin()) ShowWorkload();
                            Pause();
                            break;
                        case "4":
                            if (CheckAdmin())
                            {
                                double newValue = ReadDouble("Введіть тривалість стрижки (год): ", 0.25, 4);
                                AddValue(durations, ref itemsCount, newValue);
                                Console.WriteLine($"Записів тривалостей: {itemsCount}");
                            }
                            Pause();
                            break;
                        case "5": ShowDurations(durations, itemsCount); Pause(); break;
                        case "6":
                            if (FindMaxDurations(durations, itemsCount, out double maxTime, out int maxNumber))
                                Console.WriteLine($"Найдовша стрижка: №{maxNumber} - {maxTime:F2} год");
                            else
                                Console.WriteLine("Записів поки немає!");
                            Pause();
                            break;
                        case "7":
                            if (CheckAdmin())
                            {
                                int singlePrice = 500;
                                int[] pricesList = { 500, 700 };
                                Console.WriteLine($"int ДО методу: {singlePrice}");
                                TryChangeInt(singlePrice);
                                Console.WriteLine($"int ПІСЛЯ методу: {singlePrice}");
                                Console.WriteLine($"\nМасив[0] ДО методу: {pricesList[0]}");
                                ChangeArrayElement(pricesList);
                                Console.WriteLine($"Масив[0] ПІСЛЯ методу: {pricesList[0]}");
                            }
                            Pause();
                            break;
                        case "8":
                            if (CheckAdmin())
                            {
                                ShowDurations(durations, itemsCount);
                                int number = ReadInt("Введіть номер запису для видалення ", 0, 100);
                                RemoveAt(durations, ref itemsCount, number - 1);
                            }
                            Pause();
                            break;
                        case "9":
                            if (itemsCount == 0)
                                Console.WriteLine("Записів поки немає!");
                            else
                            {
                                Statistics(durations, itemsCount, out double sum, out double average);
                                FindMaxDurations(durations, itemsCount, out double maxT, out int maxNum);
                                Console.WriteLine($"Усього записів: {itemsCount}");
                                Console.WriteLine($"Загальний час: {sum:F2} год");
                                Console.WriteLine($"Середній час: {average:F2} год");
                                Console.WriteLine($"Найдовша стрижка: №{maxNum} ({maxT:F2} год)");
                            }
                            Pause();
                            break;
                        case "10": ShowRecords(); Pause(); break;
                        case "11":
                            if (CheckAdmin()) AddRecord();
                            Pause();
                            break;
                        case "12":
                            if (CheckAdmin()) SeedRecords();
                            Pause();
                            break;
                        case "13": SearchByClient(); Pause(); break;
                        case "14": SearchByPriceRange(); Pause(); break;
                        case "15":
                            if (CheckAdmin()) EditRecordById();
                            Pause();
                            break;
                        case "16":
                            if (CheckAdmin()) DeleteRecordById();
                            Pause();
                            break;
                        case "17": ShowSummary(); Pause(); break;
                        case "18": ShowServices(false); Pause(); break;
                        case "19":
                            if (CheckAdmin()) AddService();
                            Pause();
                            break;
                        case "20":
                            if (CheckAdmin()) DisableService();
                            Pause();
                            break;
                        case "21": ShowPivotMenu(); Pause(); break;
                        case "22": CharCodeExperiment(); Pause(); break;
                        case "23": ChangePassword(currentUserIndex); Pause(); break;
                        case "24":
                            if (CheckAdmin()) SaveAll();
                            Pause();
                            break;
                        case "25":
                            if (CheckAdmin()) LoadAll();
                            Pause();
                            break;
                        case "26":
                            if (CheckAdmin()) ExportCsv();
                            Pause();
                            break;
                        case "27":
                            if (CheckAdmin()) ImportCsv();
                            Pause();
                            break;

                        case "0":
                            Console.WriteLine("\nВихід із сесії користувача...");
                            sessionRunning = false; // повертає на екран логіна
                            break;
                        default:
                            Console.WriteLine("Такої опції не існує!");
                            Pause();
                            break;
                    }
                }
            }
        }


        static void ShowMenu()
        {
            string role = roles[currentUserIndex];
            string user = fullNames[currentUserIndex];

            Console.WriteLine($"=== БАРБЕРШОП | Користувач: {user} [{role}] ===");
            Console.WriteLine("--- ДОСТУПНІ ОПЦІЇ ---");
            Console.WriteLine("1. Довідка про програму");
            Console.WriteLine("2. Розрахунок вартості послуги від часу");
            Console.WriteLine("5. Показати список тривалостей");
            Console.WriteLine("6. Найдовша стрижка");
            Console.WriteLine("9. Показати статистику тривалостей");
            Console.WriteLine("10. Показати всі записи клієнтів (таблиця)");
            Console.WriteLine("13. Пошук записів (клієнт, майстер, послуга)");
            Console.WriteLine("14. Пошук за діапазоном цін");
            Console.WriteLine("17. Зведені підсумки вартості (Рівень Б)");
            Console.WriteLine("18. Довідник послуг (перегляд)");
            Console.WriteLine("21. Зведена таблиця послуг по місяцях (Лаба 12)");
            Console.WriteLine("22. Дослід кодувань та байтів UTF-8 (Лаба 14)");
            Console.WriteLine("23. Змінити власний пароль");

            // Опції ТІЛЬКИ для адміністратора
            if (role == "адміністратор")
            {
                Console.WriteLine("\n--- ПАНЕЛЬ АДМІНІСТРАТОРА ---");
                Console.WriteLine("3. Зведена таблиця завантаженості майстрів");
                Console.WriteLine("4. Додати тривалість");
                Console.WriteLine("7. Дослід: int проти масиву");
                Console.WriteLine("8. Видалити тривалість за номером");
                Console.WriteLine("11. Додати новий запис клієнта");
                Console.WriteLine("12. Заповнити тестовими записами (5 шт)");
                Console.WriteLine("15. Змінити запис клієнта за ID");
                Console.WriteLine("16. Видалити запис клієнта за ID (зі зсувом)");
                Console.WriteLine("19. Додати послугу в довідник");
                Console.WriteLine("20. Вимкнути послугу в довіднику");
                Console.WriteLine("24. Зберегти всі дані у файли (Лаба 15)");
                Console.WriteLine("25. Завантажити всі дані з файлів (Лаба 15)");
                Console.WriteLine("26. Експорт записів у CSV (Лаба 16)");
                Console.WriteLine("27. Імпорт записів із CSV (Лаба 16)");


            }

            Console.WriteLine("\n0. Вийти з облікового запису (Logout)");
            Console.Write("Оберіть опцію: ");
        }

        static void ShowAbout()
        {
            Console.WriteLine("Тема 19: Барбершоп. Зберігаю сутності: int номер запису, string клієнт, " +
    "\nstring майстер, int код, DateTime дата й час, int тривалість у хвилинах, double ціна, " +
    "bool чи виконано.");
        }

        static void ShowCostTable(double start, double end, double step)
        {
            Console.WriteLine(" \n   " +
                                "  Час (год):" +
                              "    Вартість (грн):");
            for (double time = start; time <= end + 1e-9; time += step) // 1e-9 заберу і подивлюсь
            {
                double price = CalculateCost(time);
                Console.WriteLine($"{time,10:F2}  {price,15:F2}");
            }
        }

        static double CalculateCost(double hours)
        {
            return
            hours * 500 + 100; // час * 500 + 100 (100 - ціна за миття голови)
        }

        static void ShowWorkload()
        {
            int mastersСount = ReadInt("Введіть кількість майстрів ", 1, 10);
            int daysСount = ReadInt("Введіть кількість днів ", 1, 7);
            int grandTotal = 0;
            Console.Write("\n");
            Console.Write("         ");
            for (int day = 1; day <= daysСount; day++)
            {
                Console.Write($"{day,8}");
            }
            Console.WriteLine($"{"Підсумок!",10}");
            for (int master = 1; master <= mastersСount; master++)
            {
                int rowSum = 0;
                Console.Write($" {master,8}");
                for (int day = 1; day <= daysСount; day++)
                {
                    int clients = master + day * 2;
                    rowSum += clients;
                    grandTotal += clients;
                    Console.Write($"{clients,8}");

                }
                Console.Write($"{rowSum,10}");
                Console.WriteLine("");
            }
            Console.Write($"{"Підсумок",8}");
            for (int days = 1; days <= daysСount; days++)
            {
                int colSum = 0;
                for (int masters = 1; masters <= mastersСount; masters++)
                {
                    int clients = masters + days * 2;
                    colSum += clients;
                }
                Console.Write($"{colSum,8}");
            }
            Console.Write($"{grandTotal,10}");
            Console.WriteLine();
        }

        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write($"{prompt}(від {min} до {max}): ");
                bool success = double.TryParse( Console.ReadLine(), out double number);
                if (!success)
                {
                    Console.WriteLine("Помилка: це не число!");
                }
                else if(number < min || number > max )
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}");
                }
                else
                {
                    return number;
                }
            }
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write($"{prompt}(від {min} до {max}): ");
                bool success = int.TryParse(Console.ReadLine(), out int number);
                if (!success)
                {
                    Console.WriteLine("Помилка: це не число!");
                }
                else if (number < min || number > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}");
                }
                else
                {
                    return number;
                }
            }
        }

        static void AddValue(double[] durations, ref int itemsCount, double newValue)
        {
            if (itemsCount >= durations.Length)
            {
                Console.WriteLine("Місць немає!");
                return;
            }
            else
            {
                durations[itemsCount] = newValue;
                itemsCount += 1;
            }
        }

        static void ShowDurations(double[] durations, int itemsCount)
        {          
            if(itemsCount == 0)
            {
                Console.WriteLine("Записів поки немає!");
                return;
            }
            Console.WriteLine(" \n   " +
               "  №: " +
               "  Тривалість (год): ");
            for (int i = 0; i < itemsCount; i++)
            {
                Console.WriteLine($" {i + 1, 5}        {durations[i], 5:F2}");
            }
        }

        static bool FindMaxDurations(double[] durations, int itemsCount, out double maxTime, out int maxNumber)
        {
            if(itemsCount == 0)
            {
                maxTime = 0;
                maxNumber = 0;
                return false;
            }

            maxTime = durations[0];
            maxNumber = 1;

            for(int i = 0; i < itemsCount; i++)
            {
                if (durations[i] > maxTime)
                {
                    maxTime = durations[i];
                    maxNumber = i + 1;
                }
            }

            return true;
        }

        static void TryChangeInt(int price)
        {
            price = price + 100; 
            Console.WriteLine($"Усередині TryChangeInt: {price}"); 
        }

        static void ChangeArrayElement(int[] prices)
        {
            prices[0] = prices[0] + 100; 
            Console.WriteLine($"Усередині ChangeArrayElement: {prices[0]}"); 
        }

        static void RemoveAt(double[] durations, ref int itemsCount, int index)
        {
            if (index < 0 || index >= itemsCount) 
            {
                Console.WriteLine("Неправильний номер запису!"); 
                return; 
            }

            for (int i = index; i < itemsCount - 1; i++) 
            {
                durations[i] = durations[i + 1]; 
            }

            itemsCount--; 
            Console.WriteLine("Запис видалено!"); 
        }

        static void Statistics(double[] durations, int itemsCount, out double sum, out double average)
        {
            sum = 0;
            for( int i = 0; i < itemsCount; i++)
            {
                sum += durations[i];
            }
            if (itemsCount > 0)
            {
                average = sum / itemsCount;
            }
            else
            {
                average = 0;
            }
        }
        static void Pause()
        {
            Console.ReadKey(true);
        }

        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();
                if (!string.IsNullOrWhiteSpace(text)) return text;
                Console.WriteLine("Помилка: поле не може бути порожнім!");
            }
        }

        static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = (Console.ReadLine() ?? "").Trim();
                string[] formats = { "dd.MM.yyyy HH:mm", "dd.MM.yyyy" };
                if (DateTime.TryParseExact(input, formats, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime result))
                {
                    return result;
                }
                Console.WriteLine("Помилка: введіть дату у форматі дд.мм.рррр гг:хх (або дд.мм.рррр)");
            }
        }

        static bool ReadBool(string prompt)
        {
            while (true)
            {
                Console.Write(prompt + " [1 - так, 0 - ні]: ");
                string ans = (Console.ReadLine() ?? "").Trim().ToLower();

                // Перевіряємо цифри або літери
                if (ans == "1" || ans == "так" || ans == "т" || ans == "+")
                    return true;

                if (ans == "0" || ans == "ні" || ans == "нi" || ans == "н" || ans == "-")
                    return false;

                Console.WriteLine("Помилка: введіть 1 (так) або 0 (ні)!");
            }
        }

        static void AddRecord()
        {
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            if (!HasActiveServices())
            {
                Console.WriteLine("Немає активних послуг у довіднику! Спочатку додайте послугу (пункт 19).");
                return;
            }


            string client = ReadName("Клієнт: ", 2, 55);
            string master = ReadName("Майстер: ", 2, 55);
            int code = ReadActiveServiceCode(); // вибирає з активного списку замість вводу наосліп
            DateTime date = ReadDate("Дата й час (дд.мм.рррр гг:хх): ");
            int mins = ReadInt("Тривалість у хвилинах ", 10, 240);
            double price = ReadDouble("Ціна (грн) ", 50, 10000);
            bool done = ReadBool("Чи виконано (так/ні): ");

            ids[count] = nextId;
            clients[count] = client;
            masters[count] = master;
            serviceCodes[count] = code;
            dates[count] = date;
            serviceDurations[count] = mins;
            prices[count] = price;
            isDone[count] = done;

            count++;
            nextId++;
            hasUnsavedChanges = true;

            Console.WriteLine($"Додано запис №{ids[count - 1]}.");
        }

        static void ShowRecords()
        {
                if (count == 0)
                {
                    Console.WriteLine("Записів поки немає!");
                    return;
                }

                // Поле для послуги тепер шириною 14 символів замість числового коду
                Console.WriteLine($"{"№",-4}{"Клієнт",-14}{"Майстер",-12}{"Послуга",-14}  {"Дата",-16} {"Хв",4} {"Ціна",8}  {"Виконано",-8}");
                for (int i = 0; i < count; i++)
                {
                    string mark = isDone[i] ? "так" : "ні";
                    string serviceName = ServiceName(serviceCodes[i]); // перекладаємо код у назву!
                Console.WriteLine($"{ids[i],-4}{Fit(clients[i], 13)} {Fit(masters[i], 11)} {Fit(serviceName, 14)}  {dates[i]:dd.MM.yyyy HH:mm} {serviceDurations[i],4} {prices[i],8:F2}  {mark,-8}");

            }
            Console.WriteLine($"\nЗаписів: {count}.");

                double weeklyRevenue = CalculateWeeklyStats(dates, serviceDurations, prices, isDone, count, out int weeklyMinutes, out double avgCheck);
                Console.WriteLine($"Завантаженість майстрів за тиждень: {weeklyMinutes} хв ({weeklyMinutes / 60.0:F1} год)");
                Console.WriteLine($"Виторг за тиждень: {weeklyRevenue:F2} грн (середній чек: {avgCheck:F2} грн)");
        }

        static void SeedRecords()
        {
            string[] sClients = { "Андрій", "Максим", "Олег", "Дмитро", "Ігор" };
            string[] sMasters = { "Артем", "Денис", "Артем", "Влад", "Денис" };
            int[] sCodes = { 1, 2, 1, 3, 2, 1 };
            int[] sDaysAgo = { 0, 2, 5, 35, 65, 95 }; // 3 за цей тиждень і 3 за попередні місяці
            int[] sMins = { 45, 60, 40, 30, 55 };
            double[] sPrices = { 500, 750, 450, 400, 700 };
            bool[] sDone = { true, true, false, true, true };

            int added = 0;
            for (int i = 0; i < sClients.Length; i++)
            {
                if (count == Capacity) break;
                ids[count] = nextId;
                clients[count] = sClients[i];
                masters[count] = sMasters[i];
                serviceCodes[count] = sCodes[i];
                dates[count] = DateTime.Now.AddDays(-i);
                serviceDurations[count] = sMins[i];
                prices[count] = sPrices[i];
                isDone[count] = sDone[i];
                count++;
                nextId++;
                added++;
            }
            hasUnsavedChanges = true;
            Console.WriteLine($"Додано тестових записів: {added}.");
        }

        static double CalculateWeeklyStats(DateTime[] datesArr, int[] durationsArr, double[] pricesArr, bool[] doneArr, int currentCount, out int totalMinutes, out double averageCheck)
        {
            double revenue = 0;
            totalMinutes = 0;
            int completedCount = 0;
            DateTime weekAgo = DateTime.Now.AddDays(-7);

            for (int i = 0; i < currentCount; i++)
            {
                if (doneArr[i] && datesArr[i] >= weekAgo)
                {
                    revenue += pricesArr[i];
                    totalMinutes += durationsArr[i];
                    completedCount++;
                }
            }

            averageCheck = completedCount > 0 ? revenue / completedCount : 0;
            return revenue;
        }


        // 1. Пошук індексу за ID (повертає номер комірки або -1, якщо не знайдено)
        static int FindIndexById(int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (ids[i] == id) return i; 
            }
            return -1; 
        }

        // 2. Пошук за частиною імені клієнта (текстове поле)
        static void SearchByClient()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає!");
                return;
            }

            Console.Write("Введіть пошуковий запит (клієнт, майстер або послуга): ");
            string query = Normalize(Console.ReadLine()); // нормалізуємо пробіли в запиті

            if (query.Length == 0)
            {
                Console.WriteLine("Нічого шукати (порожній запит).");
                return;
            }

            Console.WriteLine("Режим: 1 — шукати будь-де в рядку, 2 — тільки з початку значення");
            int mode = ReadInt("Оберіть режим ", 1, 2);

            int found = 0;
            Console.WriteLine($"\n{"№",-4}{"Клієнт",-14}{"Майстер",-12}{"Послуга",-14}{"Ціна",8}  {"Збіг у полі"}");

            for (int i = 0; i < count; i++)
            {
                string service = ServiceName(serviceCodes[i]); // беремо назву послуги за її кодом

                // Якщо mode == 1 шукаємо через IndexOf (будь-де), якщо 2 — через StartsWith (з початку)
                bool matchClient = mode == 1
                    ? clients[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    : clients[i].StartsWith(query, StringComparison.OrdinalIgnoreCase);

                bool matchMaster = mode == 1
                    ? masters[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    : masters[i].StartsWith(query, StringComparison.OrdinalIgnoreCase);

                bool matchService = mode == 1
                    ? service.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                    : service.StartsWith(query, StringComparison.OrdinalIgnoreCase);

                if (matchClient || matchMaster || matchService)
                {
                    string where = ""; // збираємо назви полів, де знайшовся збіг
                    if (matchClient) where += "Клієнт";
                    if (matchMaster) where += (where.Length > 0 ? ", " : "") + "Майстер";
                    if (matchService) where += (where.Length > 0 ? ", " : "") + "Послуга";

                    Console.WriteLine($"{ids[i],-4}{Fit(clients[i], 13)} {Fit(masters[i], 11)} {Fit(service, 13)} {prices[i],8:F2}  [{where}]");
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено записів: {found}.");
            }
        }

        static void SearchByPriceRange()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає!");
                return;
            }

            double minPrice = ReadDouble("Введіть мінімальну ціну: ", 0, 400);
            double maxPrice = ReadDouble("Введіть максимальну ціну: ", 0, 3000);

            if (minPrice > maxPrice)
            {
                Console.WriteLine("Помилка: мінімальна ціна не може бути більшою за максимальну!");
                return;
            }

            int found = 0;
            Console.WriteLine($"\n{"№",-4}{"Клієнт",-14}{"Майстер",-12}{"Ціна",8}  {"Дата",-16}");
            for (int i = 0; i < count; i++)
            {
                if (prices[i] >= minPrice && prices[i] <= maxPrice)
                {
                    Console.WriteLine($"{ids[i],-4}{Fit(clients[i], 13)} {Fit(masters[i], 11)} {prices[i],8:F2}  {dates[i]:dd.MM.yyyy HH:mm}");
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine("Записів у цьому діапазоні цін не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено записів: {found}.");
            }
        }


        // 4. Зміна запису за ID (Enter залишає старе значення)
        static void EditRecordById()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає!");
                return;
            }

            int id = ReadInt("Введіть ID запису для редагування: ", 1, int.MaxValue);
            int index = FindIndexById(id);

            if (index == -1)
            {
                Console.WriteLine($"Запису з ID {id} не знайдено!");
                return;
            }

            Console.WriteLine($"\nРедагування запису №{id} (натисніть Enter, щоб залишити без змін):");

            while (true)
            {
                Console.Write($"Клієнт [{clients[index]}]: ");
                string rawClient = Console.ReadLine() ?? "";
                if (rawClient.Trim().Length == 0) break; // Enter = лишити старе
                string normClient = Normalize(rawClient);
                if (normClient.Length >= 2 && normClient.Length <= 55 && LooksLikeName(normClient))
                {
                    clients[index] = normClient;
                    break;
                }
                Console.WriteLine("Помилка: лише літери, пробіли, дефіс і апостроф (2–55 символів)!");
            }

            // Майстер
            while (true)
            {
                Console.Write($"Майстер [{masters[index]}]: ");
                string rawMaster = Console.ReadLine() ?? "";
                if (rawMaster.Trim().Length == 0) break; // Enter = лишити старе
                string normMaster = Normalize(rawMaster);
                if (normMaster.Length >= 2 && normMaster.Length <= 55 && LooksLikeName(normMaster))
                {
                    masters[index] = normMaster;
                    break;
                }
                Console.WriteLine("Помилка: лише літери, пробіли, дефіс і апостроф (2–55 символів)!");
            }


            // Ціна
            Console.Write($"Ціна [{prices[index]:F2}]: ");
            string newPriceStr = (Console.ReadLine() ?? "").Trim();
            if (double.TryParse(newPriceStr, out double newPrice) && newPrice >= 50 && newPrice <= 10000)
            {
                prices[index] = newPrice;
            }

            Console.Write($"Виконано [{(isDone[index] ? "так" : "ні")}] (1 - так, 0 - ні, Enter - пропуск): ");
            string newDoneStr = (Console.ReadLine() ?? "").Trim();
            if (newDoneStr == "1" || newDoneStr.ToLower() == "так") isDone[index] = true;
            else if (newDoneStr == "0" || newDoneStr.ToLower() == "ні") isDone[index] = false;

            hasUnsavedChanges = true;
            Console.WriteLine("Запис успішно оновлено!");
        }

        // 5. Видалення запису за ID зі зсувом УСІХ 8 паралельних масивів
        static void DeleteRecordById()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає!");
                return;
            }

            int id = ReadInt("Введіть ID запису для видалення: ", 1, int.MaxValue);
            int index = FindIndexById(id);

            if (index == -1)
            {
                Console.WriteLine($"Запису з ID {id} не знайдено!");
                return;
            }

            Console.Write($"Справді видалити запис №{id} ({clients[index]})? 1 (так) / 0 (ні)? ");
            string confirm = (Console.ReadLine() ?? "").Trim().ToLower();
            if (confirm != "так" && confirm != "1")
            {
                Console.WriteLine("Видалення скасовано.");
                return;
            }

            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                clients[i] = clients[i + 1];
                masters[i] = masters[i + 1];
                serviceCodes[i] = serviceCodes[i + 1];
                dates[i] = dates[i + 1];
                serviceDurations[i] = serviceDurations[i + 1];
                prices[i] = prices[i + 1];
                isDone[i] = isDone[i + 1];
            }

            count--;
            hasUnsavedChanges = true;
            Console.WriteLine($"Запис №{id} успішно видалено зі зсувом! Залишилося: {count}.");
        }

        static void CalculateSummary(out int totalCount, out double totalPrice, out double minPrice, out int minId, out double maxPrice, out int maxId, out double avgPrice)
        {
            totalCount = count;
            totalPrice = 0;
            minPrice = 0;
            minId = 0;
            maxPrice = 0;
            maxId = 0;
            avgPrice = 0;

            if (count == 0) return; 

            minPrice = prices[0];
            minId = ids[0];
            maxPrice = prices[0];
            maxId = ids[0];

            for (int i = 0; i < count; i++)
            {
                totalPrice += prices[i];

                if (prices[i] < minPrice)
                {
                    minPrice = prices[i];
                    minId = ids[i];
                }

                if (prices[i] > maxPrice)
                {
                    maxPrice = prices[i];
                    maxId = ids[i];
                }
            }

            avgPrice = totalPrice / count;
        }

        // 7. Виведення підсумків на екран
        static void ShowSummary()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає!");
                return;
            }

            CalculateSummary(out int totalCount, out double totalPrice, out double minPrice, out int minId, out double maxPrice, out int maxId, out double avgPrice);

            Console.WriteLine("=== ЗВЕДЕНІ ПІДСУМКИ (ЗА ОДИН ПРОХІД) ===");
            Console.WriteLine($"Усього записів: {totalCount}");
            Console.WriteLine($"Загальна вартість усіх послуг: {totalPrice:F2} грн");
            Console.WriteLine($"Найдешевша послуга: №{minId} ({minPrice:F2} грн)");
            Console.WriteLine($"Найдорожча послуга: №{maxId} ({maxPrice:F2} грн)");
            Console.WriteLine($"Середня ціна послуги: {avgPrice:F2} грн");
        }


        // Стартові 3 послуги
        static void SeedServices()
        {
            if (catCount > 0) return; // якщо вже заповнено — виходимо
            string[] startNames = { "Стрижка", "Борода", "Комплекс" };
            for (int i = 0; i < startNames.Length; i++)
            {
                catIds[catCount] = nextCatId;
                catNames[catCount] = startNames[i];
                catActive[catCount] = true;
                catCount++;
                nextCatId++;
            }
        }

        // Шукає номер комірки послуги за її кодом (або -1, якщо не знайдено)
        static int ServiceIndex(int id)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id) return i;
            }
            return -1;
        }

        // Перекладає числовий код у назву (працює навіть для вимкнених послуг!)
        static string ServiceName(int id)
        {
            int index = ServiceIndex(id);
            if (index >= 0) return catNames[index];
            return "(невідома)"; // страховка замість падіння програми
        }

        // Виводить список послуг (onlyActive = true покаже лише увімкнені)
        static void ShowServices(bool onlyActive)
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник послуг порожній!");
                return;
            }

            Console.WriteLine($"\n{"Код",-5}{"Назва послуги",-22}{"Статус",-10}");
            int shown = 0;
            for (int i = 0; i < catCount; i++)
            {
                if (onlyActive && !catActive[i]) continue; // пропускаю вимкнені, якщо треба лише активні
                string status = catActive[i] ? "активна" : "вимкнена";
                Console.WriteLine($"{catIds[i],-5}{Fit(catNames[i], 21)} {status,-10}");
                shown++;
            }

            if (shown == 0) Console.WriteLine("Немає активних послуг!");
        }

        // Додає нову послугу з перевіркою унікальності без урахування регістру
        static void AddService()
        {
            if (catCount == CatCapacity)
            {
                Console.WriteLine("Довідник заповнений!");
                return;
            }

            string name = ReadName("Назва нової послуги: ", 2, 55);

            // Перевіряю, чи немає вже такої назви (Стрижка == стрижка)
            for (int i = 0; i < catCount; i++)
            {
                if (string.Equals(catNames[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Така послуга вже є в довіднику!");
                    return;
                }
            }

            catIds[catCount] = nextCatId;
            catNames[catCount] = name;
            catActive[catCount] = true;
            catCount++;
            nextCatId++;
            hasUnsavedChanges = true;

            Console.WriteLine($"Додано послугу: {name} (код {nextCatId - 1}).");
        }

        // Вимикає послугу замість видалення (щоб старі записи не втратили назву)
        static void DisableService()
        {
            ShowServices(false);
            if (catCount == 0) return;

            int id = ReadInt("Введіть код послуги для вимкнення ", 1, int.MaxValue);
            int index = ServiceIndex(id);

            if (index == -1)
            {
                Console.WriteLine("Послугу з таким кодом не знайдено!");
                return;
            }

            if (!catActive[index])
            {
                Console.WriteLine("Ця послуга вже вимкнена!");
                return;
            }

            catActive[index] = false; // просто вимикаю, масив не чіпаю
            hasUnsavedChanges = true;
            Console.WriteLine($"Послугу «{catNames[index]}» вимкнено.");
        }

        // Перевіряє, чи є в довіднику хоча б одна активна послуга
        static bool HasActiveServices()
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i]) return true;
            }
            return false;
        }

        // Показує тільки активні послуги і не випускає, поки не оберуть правильний активний код
        static int ReadActiveServiceCode()
        {
            ShowServices(true); // true = показує ТІЛЬКИ активні послуги
            while (true)
            {
                int id = ReadInt("Оберіть код послуги зі списку ", 1, 100);
                int idx = ServiceIndex(id);
                if (idx >= 0 && catActive[idx])
                {
                    return id; // послуга знайдена і не вимкнена
                }
                Console.WriteLine("Помилка: такої активної послуги немає (можливо, її вимкнено)!");
            }
        }

        // Метод розрахунку сітки: рахує АБО кількість, АБО суму залежно від параметра mode
        // mode = 1 (кількість записів), mode = 2 (виторг у грн)
        static double[,] BuildPivotGrid(int mode)
        {
            // Двовимірний масив: рядки = послуги (catCount), стовпці = 12 місяців (0..11)
            double[,] grid = new double[catCount, 12];

            for (int k = 0; k < count; k++)
            {
                int row = ServiceIndex(serviceCodes[k]); // номер рядка (позиція послуги в довіднику)
                int col = dates[k].Month - 1;            // номер стовпця (місяць 1..12 -> індекс 0..11)

                // Перевірка: чи послуга існує в довіднику (захист від невідомих кодів)
                if (row >= 0 && col >= 0 && col < 12)
                {
                    if (mode == 1)
                    {
                        grid[row, col]++;              // Рівень А: збільшує кількість
                    }
                    else if (mode == 2)
                    {
                        grid[row, col] += prices[k];   // Рівень Б: накопичує суму грошей
                    }
                }
            }

            return grid; // повертає готову заповнену сітку без виведення на екран
        }

        // Виведення таблиці з підсумками по краях і обов'язковою перевіркою сум
        static void PrintPivotTable(double[,] grid, int mode)
        {
            int rows = grid.GetLength(0); // кількість рядків (послуг)
            int cols = grid.GetLength(1); // кількість стовпців (12 місяців)

            string title = mode == 1 ? "КІЛЬКІСТЬ ЗАПИСІВ" : "ВИТОРГ (ГРН)";
            Console.WriteLine($"\n=== ЗВЕДЕНА ТАБЛИЦЯ ПОСЛУГ ПО МІСЯЦЯХ ({title}) ===");

            // Шапка таблиці (місяці 1..12 + стовпець підсумку)
            Console.Write($"{"Послуга",-16}");
            for (int m = 1; m <= cols; m++)
            {
                Console.Write($"{m,6}");
            }
            Console.WriteLine($"{"РАЗОМ",8}");

            double[] colTotals = new double[cols]; // накопичувач для підсумків стовпців знизу
            double rowGrandTotal = 0;               // сума всіх рядків

            // ДВА ВКЛАДЕНІ ЦИКЛИ (Рядки -> Стовпці)
            for (int i = 0; i < rows; i++)
            {
                double rowTotal = 0; // підсумок одного рядка (оголошено всередині зовнішнього циклу!)
                Console.Write($"{Fit(catNames[i], 15)} ");

                for (int j = 0; j < cols; j++)
                {
                    double val = grid[i, j];
                    rowTotal += val;
                    colTotals[j] += val;

                    if (mode == 1)
                        Console.Write($"{(int)val,6}"); // кількість виводиться цілим числом
                    else
                        Console.Write($"{val,6:0}");    // гроші округлено без копійок для компактності
                }

                // Вивожу суму рядка праворуч
                if (mode == 1)
                    Console.WriteLine($"{(int)rowTotal,8}");
                else
                    Console.WriteLine($"{rowTotal,8:0}");

                rowGrandTotal += rowTotal;
            }

            // ПІДСУМОК ЗНИЗУ (суми стовпців)
            Console.Write($"{"ПІДСУМОК",-16}");
            double colGrandTotal = 0; // сума всіх стовпців
            for (int j = 0; j < cols; j++)
            {
                colGrandTotal += colTotals[j];
                if (mode == 1)
                    Console.Write($"{(int)colTotals[j],6}");
                else
                    Console.Write($"{colTotals[j],6:0}");
            }

            // Загальний підсумок у кутку
            if (mode == 1)
                Console.WriteLine($"{(int)colGrandTotal,8}");
            else
                Console.WriteLine($"{colGrandTotal,8:0}");

            // ПЕРЕВІРКА ДЛЯ ЗВІТУ (Рівень Б)
            Console.WriteLine($"\n--- ПЕРЕВІРКА ПІДСУМКІВ ---");
            Console.WriteLine($"Сума підсумків рядків:   {rowGrandTotal:F2}");
            Console.WriteLine($"Сума підсумків стовпців: {colGrandTotal:F2}");
            if (Math.Abs(rowGrandTotal - colGrandTotal) < 1e-5)
            {
                Console.WriteLine("Результат: СУМИ ЗБІГАЮТЬСЯ (таблиця розрахована правильно!)");
            }
            else
            {
                Console.WriteLine("УВАГА: Помилка обходу сітки!");
            }
        }

        // Інтерактивне меню перемикача режимів
        static void ShowPivotMenu()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник послуг порожній!");
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Записів клієнтів поки немає! Заповніть тестовими через пункт 12.");
                return;
            }

            Console.WriteLine("\nОберіть режим зведеної таблиці:");
            Console.WriteLine("1. Кількість наданих послуг");
            Console.WriteLine("2. Загальна сума виторгу (грн)");
            int mode = ReadInt("Ваш вибір (1 або 2): ", 1, 2);

            double[,] grid = BuildPivotGrid(mode); // рахує одним методом з параметром
            PrintPivotTable(grid, mode);           // виводить таблицю
        }



        // Нормалізація рядка: прибирає пробіли по краях і стискає подвійні всередині
        static string Normalize(string input)
        {
            if (input == null) return ""; // захист від порожнього вводу
            string result = input.Trim(); // обрізаємо пробіли спереду і ззаду
            while (result.Contains("  ")) // поки є хоча б один подвійний пробіл
            {
                result = result.Replace("  ", " "); // замінюємо 2 пробіли на 1
            }
            return result;
        }

        // Перевірка тексту за змістом (тільки літери, пробіли, дефіс, апостроф)
        static bool LooksLikeName(string value)
        {
            int letters = 0; // лічильник справжніх літер
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetter(c))
                {
                    letters++; // рахує тільки літери
                }
                else if (c != ' ' && c != '-' && c != '\'') // дозволяє пробіл, дефіс, апостроф
                {
                    return false; // цифри й спецсимволи заборонені
                }
            }
            return letters >= 2; // мінімум 2 справжні літери
        }

        // Зчитування і перевірка імені / назви послуги з нормалізацією
        static string ReadName(string prompt, int minLength, int maxLength)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Normalize(Console.ReadLine()); // нормалізує ввід
                if (value.Length < minLength)
                {
                    Console.WriteLine($"Помилка: потрібно щонайменше {minLength} символи!");
                    continue;
                }
                if (value.Length > maxLength)
                {
                    Console.WriteLine($"Помилка: не більше {maxLength} символів!");
                    continue;
                }
                if (!LooksLikeName(value))
                {
                    Console.WriteLine("Помилка: дозволені лише літери, пробіли, дефіс і апостроф!");
                    continue;
                }
                return value;
            }
        }

        // Обрізання довгих рядків для рівної таблиці
        static string Fit(string value, int width)
        {
            if (value == null) value = "";
            if (value.Length <= width) return value.PadRight(width); // доповнює пробілами
            return value.Substring(0, width - 1) + "…"; // обрізає + один символ трикрапки
        }



        // Обчислення відбитка пароля (хешу) за навчальним алгоритмом методички
        static int PasswordHash(string password)
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i]; // множимо на непарне просте 31, щоб уникнути анаграм
            }
            return hash;
        }

        // Введення пароля з приховуванням символів зірочками '*'
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true); // true = не друкувати символ у консоль
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b"); // стираємо зірочку на екрані
                    }
                    continue;
                }
                password += key.KeyChar;
                Console.Write("*");
            }
        }

        // Автоматичне створення першого адміністратора при порожній базі
        static void SeedAdmin()
        {
            if (userCount > 0) return;
            userIds[userCount] = nextUserId++;
            logins[userCount] = "admin";
            hashes[userCount] = PasswordHash("admin123");
            fullNames[userCount] = "Головний Адміністратор";
            roles[userCount] = "адміністратор";
            userActive[userCount] = true;
            userCount++;
        }

        // Дослід із кодами та байтами в UTF-8
        static void CharCodeExperiment()
        {
            Console.Write("\nВведіть рядок для дослідження кодів (латиниця, кирилиця, емодзі): ");
            string input = Console.ReadLine() ?? "";

            Console.WriteLine($"\n{"Символ",-10}{"Код Unicode",-15}{"Байтів у UTF-8",-15}");
            Console.WriteLine(new string('-', 40));

            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                int code = (int)c;
                int bytes = Encoding.UTF8.GetByteCount(new char[] { c });
                Console.WriteLine($"{c,-10}{code,-15}{bytes,-15}");
            }

            Console.WriteLine(new string('-', 40));
            Console.WriteLine($"Загалом символів (Length):          {input.Length}");
            Console.WriteLine($"Загалом байтів (UTF8.GetByteCount): {Encoding.UTF8.GetByteCount(input)}");
        }

        // Реєстрація нового користувача (роль ЗАВЖДИ "користувач")
        static bool Register()
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Сховище користувачів заповнене!");
                return false;
            }

            string login = ReadText("Придумайте логін (3–20 символів): ");
            login = login.Trim();

            if (login.Length < 3 || login.Length > 20)
            {
                Console.WriteLine("Помилка: логін має бути від 3 до 20 символів!");
                return false;
            }

            // Перевірка унікальності логіна БЕЗ урахування регістру (koval == Koval)
            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Помилка: такий логін уже зайнятий!");
                    return false;
                }
            }

            string password = ReadPassword("Придумайте пароль (мін. 4 символи): ");
            if (password.Length < 4)
            {
                Console.WriteLine("Помилка: пароль занадто короткий (мінімум 4 символи)!");
                return false;
            }

            string confirm = ReadPassword("Повторіть пароль: ");
            if (password != confirm)
            {
                Console.WriteLine("Помилка: паролі не збігаються!");
                return false;
            }

            string fullName = ReadName("Прізвище та ім'я: ", 2, 40);

            // Зберігаємо новий обліковий запис
            userIds[userCount] = nextUserId++;
            logins[userCount] = login;
            hashes[userCount] = PasswordHash(password); // зберігаємо виключно відбиток
            fullNames[userCount] = fullName;
            roles[userCount] = "користувач";           // звичайний користувач за замовчуванням
            userActive[userCount] = true;
            userCount++;
            hasUnsavedChanges = true;

            Console.WriteLine($"\nКористувача «{login}» успішно створено! Тепер увійдіть.");
            return true;
        }

        // Авторизація: повертає індекс користувача або -1, якщо вхід невдалий
        static int Login()
        {
            Console.WriteLine("\n=== АВТОРИЗАЦІЯ В СИСТЕМІ ===");
            string login = ReadText("Логін: ");
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);

            for (int i = 0; i < userCount; i++)
            {
                // Звіряємо логін без урахування регістру та числовий хеш
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase)
                    && hashes[i] == hash
                    && userActive[i])
                {
                    Console.WriteLine($"\nВхід успішний! Вітаємо, {fullNames[i]} (Роль: {roles[i]}).");
                    return i;
                }
            }

            // ОДНЕ однакове повідомлення на помилку логіна або пароля (вимога безпеки методички)
            Console.WriteLine("Помилка: неправильний логін або пароль.");
            return -1;
        }

        // Рівень Б: Зміна власного пароля
        static void ChangePassword(int userIndex)
        {
            Console.WriteLine($"\n=== ЗМІНА ПАРОЛЯ ДЛЯ: {logins[userIndex]} ===");
            string currentPass = ReadPassword("Введіть поточний пароль: ");

            // Перевіряємо, чи знає користувач старий пароль
            if (PasswordHash(currentPass) != hashes[userIndex])
            {
                Console.WriteLine("Помилка: невірний поточний пароль!");
                return;
            }

            string newPass = ReadPassword("Введіть новий пароль (мін. 4 символи): ");
            if (newPass.Length < 4)
            {
                Console.WriteLine("Помилка: новий пароль занадто короткий!");
                return;
            }

            string confirmPass = ReadPassword("Повторіть новий пароль: ");
            if (newPass != confirmPass)
            {
                Console.WriteLine("Помилка: паролі не збігаються!");
                return;
            }

            // Оновлюємо хеш
            hashes[userIndex] = PasswordHash(newPass);
            hasUnsavedChanges = true;
            Console.WriteLine("Пароль успішно змінено!");
        }

        // Перевірка прав адміністратора прямо на рівні коду (вимога Рівня Б)
        static bool CheckAdmin()
        {
            if (currentUserIndex >= 0 && roles[currentUserIndex] == "адміністратор")
            {
                return true;
            }
            Console.WriteLine("\n[ВІДМОВА У ДОСТУПІ]: ця дія дозволена виключно адміністраторам!");
            return false;
        }


        // Будує повний шлях до файлу в папці запуску (bin\Debug\...)
        static string PathTo(string fileName)
        {
            return Path.Combine(AppContext.BaseDirectory, fileName);
        }

        // Збереження довідника послуг у services.txt
        static void SaveServices()
        {
            string path = PathTo("services.txt");
            string[] lines = new string[catCount]; // масив рівно на заповнені рядки

            for (int i = 0; i < catCount; i++)
            {
                lines[i] = catIds[i] + ";" + catNames[i] + ";" + catActive[i];
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8); // перезаписує файл в UTF-8
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти services.txt: {e.Message}");
            }
        }

        // Завантаження довідника послуг із services.txt
        static void LoadServices()
        {
            string path = PathTo("services.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл послуг не знайдено — буде створено початковий довідник.");
                return;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            catCount = 0; // обнуляємо перед читанням, щоб не подвоїти дані
            int maxId = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue; // пропускаємо порожні рядки
                if (catCount == CatCapacity) break;        // захист від переповнення масиву

                string[] parts = lines[i].Split(';');
                if (parts.Length != 3) continue;           // пропускаємо битий рядок

                if (!int.TryParse(parts[0], out int id)) continue;
                if (!bool.TryParse(parts[2], out bool active)) continue;

                catIds[catCount] = id;
                catNames[catCount] = parts[1];
                catActive[catCount] = active;
                catCount++;

                if (id > maxId) maxId = id;
            }

            nextCatId = maxId + 1; // наступний ID не перетнеться зі старими
        }

        // Збереження користувачів у users.txt
        static void SaveUsers()
        {
            string path = PathTo("users.txt");
            string[] lines = new string[userCount];

            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";" + logins[i] + ";" + hashes[i] + ";"
                         + fullNames[i] + ";" + roles[i] + ";" + userActive[i];
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти users.txt: {e.Message}");
            }
        }

        // Завантаження користувачів із users.txt
        static void LoadUsers()
        {
            string path = PathTo("users.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл користувачів не знайдено — буде створено адміна за замовчуванням.");
                return;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            userCount = 0; // обов'язкове обнулення
            int maxId = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;
                if (userCount == UserCapacity) break;

                string[] parts = lines[i].Split(';');
                if (parts.Length != 6) continue; // перевірка кількості полів

                if (!int.TryParse(parts[0], out int id)) continue;
                if (!int.TryParse(parts[2], out int hash)) continue;
                if (!bool.TryParse(parts[5], out bool active)) continue;

                userIds[userCount] = id;
                logins[userCount] = parts[1];
                hashes[userCount] = hash;
                fullNames[userCount] = parts[3];
                roles[userCount] = parts[4];
                userActive[userCount] = active;
                userCount++;

                if (id > maxId) maxId = id;
            }

            nextUserId = maxId + 1;
        }

        // Збереження записів клієнтів у records.txt (усі 8 полів)
        static void SaveRecords()
        {
            string path = PathTo("records.txt");
            string[] lines = new string[count]; // масив суворо на count, не на 100

            for (int i = 0; i < count; i++)
            {
                lines[i] = ids[i] + ";"
                         + clients[i] + ";"
                         + masters[i] + ";"
                         + serviceCodes[i] + ";"
                         + dates[i].ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) + ";"
                         + serviceDurations[i] + ";"
                         + prices[i].ToString(CultureInfo.InvariantCulture) + ";"
                         + isDone[i];
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8); // перезапис у UTF-8
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти records.txt: {e.Message}");
            }
        }

        // Завантаження записів клієнтів із records.txt через StreamReader
        static void LoadRecords()
        {
            string path = PathTo("records.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл записів не знайдено — починаємо з порожнього сховища.");
                return;
            }

            count = 0; // обов'язково обнуляємо перед читанням
            int maxId = 0;

            try
            {
                // using автоматично закриє файл навіть при помилці всередині
                using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Trim().Length == 0) continue; // пропускаємо порожні рядки
                        if (count == Capacity) break;          // стоп при заповненні масиву

                        string[] parts = line.Split(';');
                        if (parts.Length != 8) continue;       // пропускаємо битий рядок (має бути 8 полів)

                        if (!int.TryParse(parts[0], out int id)) continue;
                        if (!int.TryParse(parts[3], out int code)) continue;
                        if (!DateTime.TryParseExact(parts[4], "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date)) continue;
                        if (!int.TryParse(parts[5], out int mins)) continue;
                        if (!double.TryParse(parts[6], NumberStyles.Float, CultureInfo.InvariantCulture, out double price)) continue;
                        if (!bool.TryParse(parts[7], out bool done)) continue;

                        ids[count] = id;
                        clients[count] = parts[1];
                        masters[count] = parts[2];
                        serviceCodes[count] = code;
                        dates[count] = date;
                        serviceDurations[count] = mins;
                        prices[count] = price;
                        isDone[count] = done;
                        count++;

                        if (id > maxId) maxId = id;
                    }
                }
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати records.txt: {e.Message}");
            }

            nextId = maxId + 1; // гарантує, що нові ID не повторять завантажені
        }

        // Збереження всіх 3 сутностей одним викликом (Рівень Б)
        static void SaveAll()
        {
            SaveServices();
            SaveUsers();
            SaveRecords();
            hasUnsavedChanges = false; // скидаємо прапорець після збереження
            Console.WriteLine($"Усі дані збережено (послуг: {catCount}, користувачів: {userCount}, записів: {count}).");
        }

        // Завантаження всіх 3 сутностей у строго правильному порядку + вивід шляхів (Рівень А + Б)
        static void LoadAll()
        {
            Console.WriteLine("=== ПЕРЕВІРКА ФАЙЛІВ ДАНИХ ===");
            Console.WriteLine($"Послуги:     {PathTo("services.txt")}");
            Console.WriteLine($"Користувачі: {PathTo("users.txt")}");
            Console.WriteLine($"Записи:      {PathTo("records.txt")}\n");

            // Порядок важливий: спочатку довідник послуг і користувачі, потім записи!
            LoadServices();
            LoadUsers();
            LoadRecords();

            hasUnsavedChanges = false;
            Console.WriteLine($"\nЗавантажено -> послуг: {catCount}, користувачів: {userCount}, записів: {count}.");
        }

        // Запит при виході, якщо є незбережені зміни (Рівень Б)
        static void AskSaveBeforeExit()
        {
            if (!hasUnsavedChanges) return; // якщо змін не було — виходимо мовчки

            Console.Write("\nЄ незбережені зміни! Зберегти дані у файли перед виходом? [1 - так, 0 - ні]: ");
            string ans = (Console.ReadLine() ?? "").Trim().ToLower();
            if (ans == "1" || ans == "так" || ans == "т")
            {
                SaveAll();
            }
        }


        // Огортає значення в лапки, якщо там є роздільник, лапки або перенесення рядка
        static string Escape(string value)
        {
            if (value == null) return "";
            bool needQuotes = value.Contains(Separator)
                           || value.Contains("\"")
                           || value.Contains("\n");
            if (!needQuotes) return value;

            // Спочатку подвоюємо внутрішні лапки, і тільки потім огортаємо з боків
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        // Експорт усіх записів у CSV-файл для Excel
        static void ExportCsv()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів немає — нічого експортувати!");
                return;
            }

            string path = PathTo("records.csv");
            string[] lines = new string[count + 1]; // +1 рядок під заголовок

            // Заголовок першого рядка
            lines[0] = string.Join(Separator,
                "Номер", "Клієнт", "Майстер", "КодПослуги", "Дата", "Хвилини", "Ціна", "Виконано");

            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = string.Join(Separator,
                    ids[i].ToString(),
                    Escape(clients[i]),
                    Escape(masters[i]),
                    serviceCodes[i].ToString(),
                    dates[i].ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                    serviceDurations[i].ToString(),
                    prices[i].ToString("F2", CultureInfo.InvariantCulture), // крапка в дробових числах
                    isDone[i].ToString());
            }

            try
            {
                // UTF-8 із BOM (true), щоб Excel коректно відкрив кирилицю
                File.WriteAllLines(path, lines, new UTF8Encoding(true));
                Console.WriteLine($"Успішно вивантажено записів: {count}");
                Console.WriteLine($"Файл: {path}");
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("Помилка: файл не знайдено.");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Помилка: папку для збереження не знайдено.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Помилка: немає прав на запис у цю папку.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося записати файл: {e.Message}");
                Console.WriteLine("Можливо, файл зараз відкритий в Excel — закрийте його.");
            }
        }

        // Імпорт записів із CSV (без List<T>, із вибором режиму, перевірками й звітом)
        static void ImportCsv()
        {
            Console.Write("Введіть назву CSV-файлу (або Enter для records.csv): ");
            string fileName = (Console.ReadLine() ?? "").Trim();
            if (fileName.Length == 0) fileName = "records.csv";

            string path = PathTo(fileName);

            // Рівень Б: вибір поведінки ДО читання
            Console.WriteLine("Оберіть режим імпорту:");
            Console.WriteLine("1. Додати прочитані записи до наявних");
            Console.WriteLine("2. Замінити все поточне сховище");
            int mode = ReadInt("Ваш вибір ", 1, 2);

            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"Помилка: файл «{fileName}» не знайдено.");
                return;
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Помилка: папку з файлом не знайдено.");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Помилка: немає прав на читання цього файлу.");
                return;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати файл: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel.");
                return;
            }

            if (lines.Length == 0)
            {
                Console.WriteLine("Файл порожній.");
                return;
            }

            // Якщо обрано «Замінити», очищаємо сховище тільки після успішного читання файлу
            if (mode == 2)
            {
                count = 0;
                nextId = 1;
            }

            string[] errors = new string[lines.Length]; // фіксований масив під звіт про помилки
            int rejected = 0;
            int readCount = 0;
            int accepted = 0;
            int overflowCount = 0;
            bool checkedHeader = false;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue; // ігноруємо порожні рядки

                string[] parts = line.Split(Separator);

                // Перевірка першого непорожнього рядка на заголовок (перше поле — не число)
                if (!checkedHeader)
                {
                    checkedHeader = true;
                    if (!int.TryParse(parts[0].Trim(), out _))
                    {
                        Console.WriteLine($"Пропущено заголовок у рядку {i + 1}.");
                        continue;
                    }
                }

                readCount++;

                // 1. Перевірка кількості полів
                if (parts.Length != 8)
                {
                    errors[rejected++] = $"рядок {i + 1}: полів {parts.Length} замість 8";
                    continue;
                }

                // 2. Перевірка типів через TryParse (без try/catch на числах)
                if (!int.TryParse(parts[0].Trim(), out int id) || id <= 0)
                {
                    errors[rejected++] = $"рядок {i + 1}: «{parts[0]}» не є коректним номером ID";
                    continue;
                }

                string client = parts[1].Trim();
                string master = parts[2].Trim();
                if (client.Length == 0 || master.Length == 0)
                {
                    errors[rejected++] = $"рядок {i + 1}: порожнє ім'я клієнта або майстра";
                    continue;
                }

                if (!int.TryParse(parts[3].Trim(), out int code))
                {
                    errors[rejected++] = $"рядок {i + 1}: код послуги «{parts[3]}» не є числом";
                    continue;
                }

                string[] dateFormats = { "dd.MM.yyyy HH:mm", "dd.MM.yyyy" };
                if (!DateTime.TryParseExact(parts[4].Trim(), dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                {
                    errors[rejected++] = $"рядок {i + 1}: некоректна дата «{parts[4]}»";
                    continue;
                }

                if (!int.TryParse(parts[5].Trim(), out int mins) || mins <= 0)
                {
                    errors[rejected++] = $"рядок {i + 1}: тривалість «{parts[5]}» некоректна";
                    continue;
                }

                if (!double.TryParse(parts[6].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double price) || price < 0)
                {
                    errors[rejected++] = $"рядок {i + 1}: некоректна ціна «{parts[6]}»";
                    continue;
                }

                if (!bool.TryParse(parts[7].Trim(), out bool done))
                {
                    errors[rejected++] = $"рядок {i + 1}: статус «{parts[7]}» не є true/false";
                    continue;
                }

                // 3. Перевірка переповнення сховища (Рівень Б)
                if (count >= Capacity)
                {
                    overflowCount++;
                    errors[rejected++] = $"рядок {i + 1}: сховище заповнене (ліміт {Capacity})";
                    continue;
                }

                // Захист від дублікату ID у режимі додавання
                if (FindIndexById(id) >= 0) id = nextId;
                if (id >= nextId) nextId = id + 1;

                ids[count] = id;
                clients[count] = client;
                masters[count] = master;
                serviceCodes[count] = code;
                dates[count] = date;
                serviceDurations[count] = mins;
                prices[count] = price;
                isDone[count] = done;

                count++;
                accepted++;
                hasUnsavedChanges = true;
            }

            // 4. Звіт про імпорт
            Console.WriteLine("\n=== ЗВІТ ПРО ІМПОРТ CSV ===");
            Console.WriteLine($"Прочитано рядків даних: {readCount}");
            Console.WriteLine($"Прийнято: {accepted}");
            Console.WriteLine($"Відкинуто: {rejected}");
            if (overflowCount > 0)
            {
                Console.WriteLine($"З них не вмістилося через переповнення сховища: {overflowCount}");
            }

            for (int i = 0; i < rejected; i++)
            {
                Console.WriteLine($"  {errors[i]}");
            }
        }
    }
} 