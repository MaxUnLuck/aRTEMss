using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace greenhouse
{
    public partial class MainWindow : Window
    {
        // Инициализация с значениями по умолчанию для избежания предупреждений
        private ushort co2Level = 300;
        private ushort startCo2Level = 300;
        private byte cloudiness = 0;
        private double temperature = 24.5;
        private byte humidity = 65;
        private int uvMinutesActive = 0;
        private int irMinutesActive = 0;

        private DispatcherTimer? simulationTimer = null;
        private DateTime simulationTime;
        private Random random = new Random();
        private uint minutesCounter = 0;

        private bool isUvSystemActive = false;
        private bool isIrSystemActive = false;
        private bool isCo2SystemActive = false;
        private DateTime lastIrActivation;

        private string logFile = string.Empty;

        public MainWindow()
        {
            InitializeComponent();
            InitializeSystem();
        }

        // Закрытие окна - остановка таймера
        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            if (simulationTimer != null)
            {
                simulationTimer.Stop();
                simulationTimer = null;
            }
        }

        private void btnStart_Click(object sender, RoutedEventArgs e)
        {
            if (simulationTimer == null)
            {
                simulationTimer = new DispatcherTimer();
                simulationTimer.Interval = TimeSpan.FromSeconds(1);
                simulationTimer.Tick += SimulationTimer_Tick;
                simulationTimer.Start();

                btnStart.IsEnabled = false;
                btnStop.IsEnabled = true;
                btnStop.Background = new SolidColorBrush(Color.FromRgb(244, 67, 54)); // Красный

                WriteToLogFile("Симуляция запущена");
            }
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            if (simulationTimer != null)
            {
                simulationTimer.Stop();
                simulationTimer = null;

                btnStart.IsEnabled = true;
                btnStop.IsEnabled = false;
                btnStop.Background = new SolidColorBrush(Color.FromRgb(158, 158, 158)); // Серый

                WriteToLogFile("Симуляция остановлена");
            }
        }

        private void SimulationTimer_Tick(object? sender, EventArgs e)
        {
            simulationTime = simulationTime.AddMinutes(1);
            minutesCounter++;

            // Обновление показателей каждые 20 минут
            if (minutesCounter % 20 == 0)
            {
                if (!isUvSystemActive)
                {
                    double change = (random.NextDouble() * 100) - 50;
                    co2Level = Convert.ToUInt16(Math.Max(300, Math.Min(1300, co2Level + change)));
                }

                double cloudChange = (random.NextDouble() * 26) - 13;
                cloudiness = Convert.ToByte(Math.Max(0, Math.Min(100, cloudiness + cloudChange)));

                // Небольшие изменения температуры и влажности
                double tempChange = (random.NextDouble() * 2) - 1;
                temperature = Math.Max(20, Math.Min(30, temperature + tempChange));

                byte humidChange = (byte)((random.NextDouble() * 10) - 5);
                humidity = Convert.ToByte(Math.Max(40, Math.Min(80, humidity + humidChange)));
            }

            // Логика УФ системы (включение в 6:00, выключение в 7:00)
            if (simulationTime.Hour == 6 && simulationTime.Minute == 0 && !isUvSystemActive)
            {
                isUvSystemActive = true;
                uvMinutesActive = 0;
                WriteToLogFile("Включена система УФ облучения");
            }
            else if (simulationTime.Hour == 7 && simulationTime.Minute == 0 && isUvSystemActive)
            {
                isUvSystemActive = false;
                uvMinutesActive = 0;
                WriteToLogFile("Отключена система УФ облучения");
            }

            // Счетчик минут для УФ системы
            if (isUvSystemActive)
            {
                uvMinutesActive++;
                if (uvMinutesActive > 60) uvMinutesActive = 60;
            }

            // Логика CO₂ системы
            if (simulationTime.Hour == 6 && simulationTime.Minute == 0 && !isCo2SystemActive)
            {
                isCo2SystemActive = true;
                startCo2Level = co2Level;
                WriteToLogFile("Включена система поднятия CO₂");
            }

            if (isCo2SystemActive)
            {
                co2Level += 10;
                if (co2Level > 1200)
                {
                    co2Level = 1200;
                    isCo2SystemActive = false;
                    WriteToLogFile("Отключена система поднятия CO₂");
                }
            }

            // Логика ИК системы
            bool isDayTime = simulationTime.Hour >= 6 && simulationTime.Hour < 20;
            bool isCloudy = cloudiness > 50;
            bool shouldActivateIr = isDayTime && isCloudy &&
                                  (simulationTime - lastIrActivation) > TimeSpan.FromHours(1);

            if (shouldActivateIr && !isIrSystemActive)
            {
                isIrSystemActive = true;
                irMinutesActive = 0;
                lastIrActivation = simulationTime;
                WriteToLogFile("Включен ИК обогрев");
            }

            // Счетчик минут для ИК системы
            if (isIrSystemActive)
            {
                irMinutesActive++;
                if (irMinutesActive >= 60) // Через 60 минут выключаем
                {
                    isIrSystemActive = false;
                    double hourlyConsumption = Math.Round(5 + random.NextDouble() * 10, 2);
                    WriteToLogFile($"Выключен ИК обогрев. Потреблено: {hourlyConsumption} кВт·ч");
                    irMinutesActive = 0;
                }
            }

            UpdateDisplay();
        }

        private void InitializeSystem()
        {
            simulationTime = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 5, 30, 0);

            co2Level = Convert.ToUInt16(random.Next(300, 801));
            cloudiness = Convert.ToByte(random.Next(35, 66));
            temperature = 24.5;
            humidity = 65;
            uvMinutesActive = 0;
            irMinutesActive = 0;

            isUvSystemActive = false;
            isIrSystemActive = false;
            isCo2SystemActive = false;

            lastIrActivation = simulationTime - TimeSpan.FromHours(1);

            // Создаем файл лога
            string fileName = $"log_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            File.Create(fileName).Close();
            logFile = fileName;

            UpdateDisplay();
            WriteToLogFile($"Система инициализирована. CO₂: {co2Level} ppm, Облачность: {cloudiness}%");
        }

        private void UpdateDisplay()
        {
            // Обновление времени
            tBSimulationTime.Text = "Время: " + simulationTime.ToString("HH:mm");

            // Обновление состояний систем - теперь только "Выкл." или "Активна"
            tBUVState.Text = isUvSystemActive ? "Активна" : "Выкл.";
            tBUVState.Foreground = isUvSystemActive ? Brushes.Green : Brushes.Red;

            tBIKState.Text = isIrSystemActive ? "Активна" : "Выкл.";
            tBIKState.Foreground = isIrSystemActive ? Brushes.Green : Brushes.Red;

            tBCO2State.Text = isCo2SystemActive ? "Активна" : "Выкл.";
            tBCO2State.Foreground = isCo2SystemActive ? Brushes.Green : Brushes.Red;

            // Обновление цифровых значений систем
            tBUvValue.Text = isUvSystemActive ? $"{uvMinutesActive} мин" : "0 мин";
            tBIkValue.Text = isIrSystemActive ? $"{irMinutesActive} мин" : "0 мин";
            tBCo2Value.Text = $"{co2Level} ppm";

            // Цвета для значений CO₂ в системной панели
            if (co2Level < 800)
            {
                tBCo2Value.Foreground = Brushes.Orange;
            }
            else if (co2Level <= 1200)
            {
                tBCo2Value.Foreground = Brushes.Green;
            }
            else
            {
                tBCo2Value.Foreground = Brushes.Red;
            }

            // Обновление показателей
            tBCloudsValue.Text = $"{cloudiness}%";
            tBCO2Value.Text = $"{co2Level} ppm";
            tBTemperature.Text = $"{temperature:F1}°C";
            tBHumidity.Text = $"{humidity}%";

            // Цветовые индикаторы для CO₂ в показателях
            if (co2Level < 800)
            {
                tBCO2Value.Foreground = Brushes.Orange;
            }
            else if (co2Level <= 1200)
            {
                tBCO2Value.Foreground = Brushes.Green;
            }
            else
            {
                tBCO2Value.Foreground = Brushes.Red;
            }
        }

        private void WriteToLogFile(string message)
        {
            try
            {
                if (!string.IsNullOrEmpty(logFile))
                {
                    string logEntry = $"{simulationTime:dd.MM.yyyy HH:mm:ss} - {message}";
                    File.AppendAllText(logFile, logEntry + Environment.NewLine);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка записи в лог: {ex.Message}");
            }
        }
    }
}