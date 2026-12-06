using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Core.Models;
using Core.Repositories;
using Core.Storage;
using WPF.Commands;

namespace WPF.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private const string DefaultSqlWorldName = "CrazyUniverseWorld";

        private readonly IWorldStorage _storage;

        private Repository<Penguin> _penguinRepo = new();
        private Repository<Monkey> _monkeyRepo = new();
        private Repository<SuperLion> _lionRepo = new();
        private Repository<Dragon> _dragonRepo = new();
        private Repository<Phoenix> _phoenixRepo = new();
        private Repository<Yeti> _yetiRepo = new();
        private Repository<Zebra> _zebraRepo = new();

        private BaseAnimal? _selectedAnimal;
        private string _searchText = string.Empty;
        private int _workload = 5;
        private bool _isParallel;
        private bool _isLoadingWorld;
        private CancellationTokenSource? _cts;

        public ObservableCollection<BaseAnimal> CurrentAnimals { get; } = new();
        public ObservableCollection<string> LogEntries { get; } = new();
        public ObservableCollection<string> ReportEntries { get; } = new();

        public BaseAnimal? SelectedAnimal
        {
            get => _selectedAnimal;
            set
            {
                _selectedAnimal = value;
                OnPropertyChanged();
            }
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                _searchText = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FilteredAnimals));
            }
        }

        public int Workload
        {
            get => _workload;
            set
            {
                _workload = value;
                OnPropertyChanged();
            }
        }

        public bool IsParallel
        {
            get => _isParallel;
            set
            {
                _isParallel = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<BaseAnimal> FilteredAnimals
        {
            get
            {
                var filtered = CurrentAnimals.AsEnumerable();
                if (!string.IsNullOrWhiteSpace(SearchText))
                {
                    filtered = filtered.Where(a => a.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
                }
                return new ObservableCollection<BaseAnimal>(filtered);
            }
        }

        public ICommand SortCommand { get; }
        public ICommand GroupCommand { get; }

        public ICommand AddPenguinCommand { get; }
        public ICommand AddMonkeyCommand { get; }
        public ICommand AddLionCommand { get; }
        public ICommand AddDragonCommand { get; }
        public ICommand AddPhoenixCommand { get; }
        public ICommand AddYetiCommand { get; }
        public ICommand AddZebraCommand { get; }

        public ICommand RemoveCommand { get; }
        public ICommand CrazyActionCommand { get; }
        public ICommand StartSimulationCommand { get; }
        public ICommand CancelSimulationCommand { get; }

        public ICommand SaveWorldCommand { get; }
        public ICommand LoadWorldCommand { get; }

        public MainViewModel(IWorldStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));

            AttachAllRepositoryEvents();

            AddPenguinCommand = new RelayCommand(_ =>
            {
                _penguinRepo.Add(new Penguin("Pingu", 100));
                RefreshCurrentList();
            });
            AddMonkeyCommand = new RelayCommand(_ =>
            {
                _monkeyRepo.Add(new Monkey("Abu", 100));
                RefreshCurrentList();
            });
            AddLionCommand = new RelayCommand(_ =>
            {
                _lionRepo.Add(new SuperLion("Simba", 100));
                RefreshCurrentList();
            });
            AddDragonCommand = new RelayCommand(_ =>
            {
                _dragonRepo.Add(new Dragon("Smaug"));
                RefreshCurrentList();
            });
            AddPhoenixCommand = new RelayCommand(_ =>
            {
                _phoenixRepo.Add(new Phoenix("Fawkes"));
                RefreshCurrentList();
            });
            AddYetiCommand = new RelayCommand(_ =>
            {
                _yetiRepo.Add(new Yeti("Abominable"));
                RefreshCurrentList();
            });
            AddZebraCommand = new RelayCommand(_ =>
            {
                _zebraRepo.Add(new Zebra("Marty", 100));
                RefreshCurrentList();
            });

            RemoveCommand = new RelayCommand(_ =>
            {
                if (SelectedAnimal is Penguin p) _penguinRepo.Remove(p);
                else if (SelectedAnimal is Monkey m) _monkeyRepo.Remove(m);
                else if (SelectedAnimal is SuperLion l) _lionRepo.Remove(l);
                else if (SelectedAnimal is Dragon d) _dragonRepo.Remove(d);
                else if (SelectedAnimal is Phoenix ph) _phoenixRepo.Remove(ph);
                else if (SelectedAnimal is Yeti y) _yetiRepo.Remove(y);
                else if (SelectedAnimal is Zebra z) _zebraRepo.Remove(z);

                RefreshCurrentList();
            }, _ => SelectedAnimal != null);

            CrazyActionCommand = new RelayCommand(_ =>
            {
                if (SelectedAnimal is Penguin p) _penguinRepo.PerformCrazyAction(p);
                else if (SelectedAnimal is Monkey m) _monkeyRepo.PerformCrazyAction(m);
                else if (SelectedAnimal is SuperLion l) _lionRepo.PerformCrazyAction(l);
                else if (SelectedAnimal is Dragon d) _dragonRepo.PerformCrazyAction(d);
                else if (SelectedAnimal is Phoenix ph) _phoenixRepo.PerformCrazyAction(ph);
                else if (SelectedAnimal is Yeti y) _yetiRepo.PerformCrazyAction(y);
                else if (SelectedAnimal is Zebra z) _zebraRepo.PerformCrazyAction(z);

                RefreshCurrentList();
            }, _ => SelectedAnimal != null);

            StartSimulationCommand = new RelayCommand(async _ => await RunSimulationAsync());
            CancelSimulationCommand = new RelayCommand(_ => _cts?.Cancel());

            SortCommand = new RelayCommand(_ =>
            {
                var sorted = FilteredAnimals.OrderByDescending(a => a.Energy).ToList();
                CurrentAnimals.Clear();
                foreach (var item in sorted)
                {
                    CurrentAnimals.Add(item);
                }
                OnPropertyChanged(nameof(FilteredAnimals));
            });

            GroupCommand = new RelayCommand(_ =>
            {
                var groups = CurrentAnimals.GroupBy(a => a.GetType().Name);
                AddLog("--- Grouping by types ---");
                foreach (var group in groups)
                {
                    AddLog($"Type: {group.Key}, Count: {group.Count()}");
                }
            });

            SaveWorldCommand = new RelayCommand(async _ => await SaveWorldAsync());
            LoadWorldCommand = new RelayCommand(async _ => await LoadWorldAsync());

            _penguinRepo.Add(new Penguin("Kowalski", 90));
            _penguinRepo.Add(new Penguin("Rico", 85));
            _dragonRepo.Add(new Dragon("Smaug"));
            _phoenixRepo.Add(new Phoenix("Fawkes"));
            _yetiRepo.Add(new Yeti("Abominable"));

            RefreshCurrentList();
        }

        private async Task SaveWorldAsync()
        {
            try
            {
                var dto = WorldMapper.ToDto(GetAllAnimals());
                await _storage.SaveAsync(dto, DefaultSqlWorldName);
                AddLog($"World '{DefaultSqlWorldName}' saved to database.");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save world: {ex.Message}", "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
                AddLog($"Save error: {ex.Message}");
            }
        }

        private async Task LoadWorldAsync()
        {
            try
            {
                var dto = await _storage.LoadAsync(DefaultSqlWorldName);
                var restoredAnimals = WorldMapper.FromDto(dto);

                ReplaceWorld(restoredAnimals);
                AddLog($"World '{DefaultSqlWorldName}' loaded from database ({restoredAnimals.Count} animals).");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load world: {ex.Message}", "Load Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                AddLog($"Load error: {ex.Message}");
            }
        }

        private void ReplaceWorld(IEnumerable<BaseAnimal> restoredAnimals)
        {
            _isLoadingWorld = true;
            try
            {
                _penguinRepo = new Repository<Penguin>();
                _monkeyRepo = new Repository<Monkey>();
                _lionRepo = new Repository<SuperLion>();
                _dragonRepo = new Repository<Dragon>();
                _phoenixRepo = new Repository<Phoenix>();
                _yetiRepo = new Repository<Yeti>();
                _zebraRepo = new Repository<Zebra>();

                AttachAllRepositoryEvents();

                foreach (var animal in restoredAnimals)
                {
                    switch (animal)
                    {
                        case Penguin p: _penguinRepo.Add(p); break;
                        case Monkey m: _monkeyRepo.Add(m); break;
                        case SuperLion l: _lionRepo.Add(l); break;
                        case Dragon d: _dragonRepo.Add(d); break;
                        case Phoenix ph: _phoenixRepo.Add(ph); break;
                        case Yeti y: _yetiRepo.Add(y); break;
                        case Zebra z: _zebraRepo.Add(z); break;
                    }
                }

                SelectedAnimal = null;
                RefreshCurrentList();
            }
            finally
            {
                _isLoadingWorld = false;
            }
        }

        private IEnumerable<BaseAnimal> GetAllAnimals()
        {
            foreach (var item in _penguinRepo.GetAll()) yield return item;
            foreach (var item in _monkeyRepo.GetAll()) yield return item;
            foreach (var item in _lionRepo.GetAll()) yield return item;
            foreach (var item in _dragonRepo.GetAll()) yield return item;
            foreach (var item in _phoenixRepo.GetAll()) yield return item;
            foreach (var item in _yetiRepo.GetAll()) yield return item;
            foreach (var item in _zebraRepo.GetAll()) yield return item;
        }

        private void AttachAllRepositoryEvents()
        {
            SetupEvents(_penguinRepo);
            SetupEvents(_monkeyRepo);
            SetupEvents(_lionRepo);
            SetupEvents(_dragonRepo);
            SetupEvents(_phoenixRepo);
            SetupEvents(_yetiRepo);
            SetupEvents(_zebraRepo);
        }

        private async Task RunSimulationAsync()
        {
            _cts = new CancellationTokenSource();
            ReportEntries.Clear();
            var stopwatch = Stopwatch.StartNew();

            var selectedList = CurrentAnimals.Take(3).ToList();
            if (!selectedList.Any()) return;

            try
            {
                if (IsParallel)
                {
                    var tasks = selectedList.Select(animal => Task.Run(() =>
                    {
                        try
                        {
                            return animal.SimulateActivity(Workload, _cts.Token);
                        }
                        catch (OperationCanceledException)
                        {
                            return $"{animal.Name}: Cancelled.";
                        }
                        catch (Exception ex)
                        {
                            return $"{animal.Name}: Error - {ex.Message}";
                        }
                    }, _cts.Token));

                    var results = await Task.WhenAll(tasks);
                    foreach (var res in results) ReportEntries.Add(res);
                }
                else
                {
                    foreach (var animal in selectedList)
                    {
                        try
                        {
                            var res = animal.SimulateActivity(Workload, _cts.Token);
                            ReportEntries.Add(res);
                        }
                        catch (OperationCanceledException)
                        {
                            ReportEntries.Add($"{animal.Name}: Cancelled.");
                            break;
                        }
                        catch (Exception ex)
                        {
                            ReportEntries.Add($"{animal.Name}: Error - {ex.Message}");
                        }
                    }
                }
            }
            finally
            {
                stopwatch.Stop();
                ReportEntries.Add($"Total execution time: {stopwatch.ElapsedMilliseconds} ms");
            }
        }

        private void SetupEvents<T>(Repository<T> repo) where T : BaseAnimal
        {
            repo.OnItemAdded += (newItem, neighbor) =>
            {
                if (_isLoadingWorld) return;
                AddLog($"{neighbor.Name} welcomes newcomer {newItem.Name}!");
            };

            repo.OnItemRemoved += (removedItem, neighbor) =>
            {
                if (_isLoadingWorld) return;
                AddLog($"{neighbor.Name} says goodbye to departed {removedItem.Name}.");
            };

            repo.OnCrazyActionTriggered += (source, neighbor) =>
            {
                neighbor.Energy = Math.Max(0, neighbor.Energy - 10);
                AddLog($"{neighbor.Name} reacted to CrazyAction from {source.Name}! Energy became {neighbor.Energy}.");
            };
        }

        private void RefreshCurrentList()
        {
            CurrentAnimals.Clear();
            foreach (var animal in GetAllAnimals())
            {
                CurrentAnimals.Add(animal);
            }

            OnPropertyChanged(nameof(FilteredAnimals));
        }

        private void AddLog(string message)
        {
            LogEntries.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}