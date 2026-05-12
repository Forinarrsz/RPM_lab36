using System;
using System.Collections.Generic;
using System.IO;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;


namespace RPM_lab36
{
    public partial class MainWindow : Window
    {
        private CancellationTokenSource _cancelSource;
        private CancellationTokenSource _searchCancelSource;

        public MainWindow()
        {
            InitializeComponent();
        }

        // Задание 1: Синхронная и асинхронная операция
        private void btnSync_Click(object sender, RoutedEventArgs e)
        {
            tbStatus.Text = "Синхронная операция началась...";
            btnSync.IsEnabled = false;

            // Блокировка UI-потока на 5 секунд
            Thread.Sleep(5000);

            tbStatus.Text = "Синхронная операция завершена!";
            btnSync.IsEnabled = true;
        }

        private async void btnAsync_Click(object sender, RoutedEventArgs e)
        {
            tbStatus.Text = "Асинхронная операция началась...";
            btnAsync.IsEnabled = false;

            // Не блокирует UI-поток
            await Task.Delay(5000);

            tbStatus.Text = "Асинхронная операция завершена!";
            btnAsync.IsEnabled = true;
        }

        // Задание 2: Асинхронный метод с возвратом результата
        private async Task<string> GetDataAsync()
        {
            await Task.Delay(3000);
            return "Данные успешно загружены!";
        }

        private async void btnGetData_Click(object sender, RoutedEventArgs e)
        {
            tbData.Text = "Загрузка...";
            btnGetData.IsEnabled = false;
            string result = await GetDataAsync();
            tbData.Text = result;
            btnGetData.IsEnabled = true;
        }

        // Задание 3: Асинхронный прогресс-бар
        private async void btnProgress_Click(object sender, RoutedEventArgs e)
        {
            btnProgress.IsEnabled = false;
            progressBar.Value = 0;
            for (int i = 0; i <= 100; i++)
            {
                await Task.Delay(50);
                progressBar.Value = i;
                tbProgress.Text = $"Прогресс: {i}%";
            }
            btnProgress.IsEnabled = true;
        }

        // Задание 4: Параллельное выполнение задач
        private async Task<string> OperationAsync(string name, int delay)
        {
            await Task.Delay(delay);
            return $"Операция {name} завершена за {delay} мс";
        }

        private async void btnParallel_Click(object sender, RoutedEventArgs e)
        {
            tbResult.Text = "Запуск операций...";
            btnParallel.IsEnabled = false;

            var task1 = OperationAsync("A", 2000);
            var task2 = OperationAsync("B", 1000);
            var task3 = OperationAsync("C", 3000);

            // Ожидание завершения всех задач параллельно
            string[] results = await Task.WhenAll(task1, task2, task3);

            tbResult.Text = "Результаты:\n" + string.Join("\n", results);
            tbResult.Text += "\nОбщее время выполнения: ~3000 мс";
            btnParallel.IsEnabled = true;
        }

        // Задание 5: Обработка ошибок
        private async Task<string> FaultyOperationAsync()
        {
            await Task.Delay(1000);
            throw new InvalidOperationException("Что-то пошло не так!");
        }

        private async void btnFault_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                tbResult.Text = "Выполняется опасная операция...";
                btnFault.IsEnabled = false;
                string result = await FaultyOperationAsync();
                tbResult.Text = result;
            }
            catch (InvalidOperationException ex)
            {
                tbResult.Text = $"Ошибка: {ex.Message}";
            }
            catch (Exception ex)
            {
                tbResult.Text = $"Неожиданная ошибка: {ex.Message}";
            }
            finally
            {
                btnFault.IsEnabled = true;
            }
        }

        // Самостоятельная работа 1: Отмена операции через CancellationToken
        private async void btnStartCancel_Click(object sender, RoutedEventArgs e)
        {
            _cancelSource = new CancellationTokenSource();
            CancellationToken token = _cancelSource.Token;
            btnStartCancel.IsEnabled = false;
            btnCancel.IsEnabled = true;
            progressCancel.Value = 0;
            tbCancelStatus.Text = "Выполняется...";

            try
            {
                await LongOperationWithCancelAsync(100, token);
                tbCancelStatus.Text = "Операция завершена успешно!";
            }
            catch (OperationCanceledException)
            {
                tbCancelStatus.Text = "Операция отменена пользователем";
            }
            catch (Exception ex)
            {
                tbCancelStatus.Text = $"Ошибка: {ex.Message}";
            }
            finally
            {
                btnStartCancel.IsEnabled = true;
                btnCancel.IsEnabled = false;
                _cancelSource?.Dispose();
            }
        }

        private async Task LongOperationWithCancelAsync(int steps, CancellationToken token)
        {
            for (int i = 0; i <= steps; i++)
            {
                token.ThrowIfCancellationRequested();
                await Task.Delay(100, token);
                progressCancel.Value = i;
                tbCancelStatus.Text = $"Прогресс: {i}%";
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            _cancelSource?.Cancel();
            btnCancel.IsEnabled = false;
        }

        // Самостоятельная работа 2: IProgress для точного обновления UI
        private async void btnIProgress_Click(object sender, RoutedEventArgs e)
        {
            btnIProgress.IsEnabled = false;
            progressIP.Value = 0;
            tbIPStatus.Text = "Запуск...";

            var progress = new Progress<ProgressReport>(report =>
            {
                progressIP.Value = report.Percent;
                tbIPStatus.Text = $"Шаг {report.Current}/{report.Total}: {report.Message}";
            });

            try
            {
                string result = await ProcessWithProgressAsync(progress);
                tbIPStatus.Text = result;
            }
            catch (Exception ex)
            {
                tbIPStatus.Text = $"Ошибка: {ex.Message}";
            }
            finally
            {
                btnIProgress.IsEnabled = true;
            }
        }

        private class ProgressReport
        {
            public int Percent { get; set; }
            public int Current { get; set; }
            public int Total { get; set; }
            public string Message { get; set; }
        }

        private async Task<string> ProcessWithProgressAsync(IProgress<ProgressReport> progress)
        {
            int totalSteps = 50;
            for (int i = 0; i <= totalSteps; i++)
            {
                await Task.Delay(80);
                progress?.Report(new ProgressReport
                {
                    Percent = i * 100 / totalSteps,
                    Current = i,
                    Total = totalSteps,
                    Message = i < totalSteps / 2 ? "Обработка данных..." : "Финализация..."
                });
            }
            return "Обработка завершена!";
        }

        // Самостоятельная работа 3: Асинхронный поиск файлов
        private void btnBrowse_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    txtFolderPath.Text = dialog.SelectedPath;
                }
            }
        }

        private async void btnSearch_Click(object sender, RoutedEventArgs e)
        {
            string mask = txtFileMask.Text;
            string path = txtFolderPath.Text;

            if (!Directory.Exists(path))
            {
                System.Windows.MessageBox.Show("Указанная папка не существует!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _searchCancelSource = new CancellationTokenSource();
            CancellationToken token = _searchCancelSource.Token;
            btnSearch.IsEnabled = false;
            btnSearchCancel.IsEnabled = true;
            lbFiles.Items.Clear();
            tbSearchStatus.Text = $"Поиск файлов {mask} в {path}...";

            var progress = new Progress<SearchProgress>(report =>
            {
                progressSearch.Value = report.Percent;
                tbSearchStatus.Text = $"Обработано папок: {report.ProcessedFolders} | Найдено файлов: {report.FoundFiles.Count}";
                if (report.NewFiles != null)
                {
                    foreach (var file in report.NewFiles)
                    {
                        lbFiles.Items.Add(file);
                    }
                }
            });

            try
            {
                var result = await SearchFilesAsync(path, mask, progress, token);
                tbSearchStatus.Text = $"Найдено файлов: {result.Count}";
            }
            catch (OperationCanceledException)
            {
                tbSearchStatus.Text = "Поиск отменен";
            }
            catch (UnauthorizedAccessException ex)
            {
                tbSearchStatus.Text = $"Нет доступа: {ex.Message}";
            }
            catch (Exception ex)
            {
                tbSearchStatus.Text = $"Ошибка: {ex.Message}";
            }
            finally
            {
                btnSearch.IsEnabled = true;
                btnSearchCancel.IsEnabled = false;
                progressSearch.Value = 100;
                _searchCancelSource?.Dispose();
            }
        }

        private void btnSearchCancel_Click(object sender, RoutedEventArgs e)
        {
            _searchCancelSource?.Cancel();
            btnSearchCancel.IsEnabled = false;
        }

        private class SearchProgress
        {
            public int Percent { get; set; }
            public int ProcessedFolders { get; set; }
            public List<string> FoundFiles { get; set; } = new List<string>();
            public List<string> NewFiles { get; set; }
        }

        private async Task<List<string>> SearchFilesAsync(string rootPath, string searchPattern, IProgress<SearchProgress> progress, CancellationToken token)
        {
            var foundFiles = new List<string>();
            var allFolders = new List<string>();
            await CollectFoldersAsync(rootPath, allFolders, token);

            int totalFolders = allFolders.Count;
            int processed = 0;

            foreach (var folder in allFolders)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var files = await Task.Run(() => Directory.GetFiles(folder, searchPattern, SearchOption.TopDirectoryOnly), token);
                    if (files.Length > 0)
                    {
                        var newFiles = new List<string>();
                        foreach (var file in files)
                        {
                            foundFiles.Add(file);
                            newFiles.Add(Path.GetFileName(file));
                        }
                        progress?.Report(new SearchProgress
                        {
                            Percent = totalFolders > 0 ? processed * 100 / totalFolders : 0,
                            ProcessedFolders = processed,
                            FoundFiles = foundFiles,
                            NewFiles = newFiles
                        });
                    }
                }
                catch (UnauthorizedAccessException) { }
                processed++;
                await Task.Delay(10, token);
            }

            progress?.Report(new SearchProgress
            {
                Percent = 100,
                ProcessedFolders = processed,
                FoundFiles = foundFiles,
                NewFiles = null
            });

            return foundFiles;
        }

        private Task CollectFoldersAsync(string rootPath, List<string> folders, CancellationToken token)
        {
            return Task.Run(() => CollectFoldersRecursive(rootPath, folders, token), token);
        }

        private void CollectFoldersRecursive(string path, List<string> folders, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                folders.Add(path);
                foreach (var dir in Directory.GetDirectories(path))
                {
                    CollectFoldersRecursive(dir, folders, token);
                }
            }
            catch (UnauthorizedAccessException) { }
        }
    }
}