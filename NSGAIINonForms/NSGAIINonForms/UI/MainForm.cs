using NSGAIINonForms.Algorithm;
using OrarNsga2;

namespace NSGAIINonForms.UI
{
    public class MainForm : Form
    {
        private const string TeacherAxisLabel = "Ferestre prezenta profesori (par + impar)";

        private sealed class SolutionRow
        {
            public int Index { get; init; }
            public int Front { get; init; }
            public double StudentObj { get; init; }
            public double TeacherObj { get; init; }
            public int Conflicts { get; init; }
            public string Crowding { get; init; } = string.Empty;
            public Chromosome Chromosome { get; init; } = null!;
        }

        // Starea
        private DateOrar? _dateOrar;
        private List<Population> _fronts = new();
        private Chromosome? _selectedChromosome;
        private HashSet<(int Row, int Col)> _currentConflicts = new();
        private CancellationTokenSource? _cts;
        private bool _syncingSelection;

        // Componente pentru input + parametrii
        private readonly TextBox _txtInputPath = new();
        private readonly Button _btnBrowse = new();
        private readonly Label _lblDatasetInfo = new();

        private readonly NumericUpDown _numPopulation = new();
        private readonly NumericUpDown _numGenerations = new();
        private readonly NumericUpDown _numCrossover = new();
        private readonly NumericUpDown _numMutation = new();
        private readonly CheckBox _chkAutoMutation = new();
        private readonly Button _btnRun = new();
        private readonly Button _btnCancel = new();
        private readonly ProgressBar _progressBar = new();
        private readonly Label _lblStatus = new();

        // Panoul din stanga (plot + tabelul cu solutii)
        private readonly RadioButton _rbParetoOnly = new();
        private readonly RadioButton _rbAllFronts = new();
        private readonly ParetoPlotControl _paretoPlot = new();
        private readonly DataGridView _dgvSolutions = new();

        // Panoul din dreapta (vizualizare orar)
        private readonly Label _lblSelectedSolution = new();
        private readonly ComboBox _cmbFilterType = new();
        private readonly ComboBox _cmbFilterEntity = new();
        private readonly DataGridView _dgvWeeklyGrid = new();
        private readonly ComboBox _cmbYearFilter = new();
        private readonly DataGridView _dgvAllActivities = new();

        public MainForm()
        {
            Text = "NSGA-II pentru optimizare multi-obiectiv (orar universitar)";
            Size = new Size(1380, 840);
            MinimumSize = new Size(1080, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(248, 250, 252);
            Font = new Font("Segoe UI", 9f);

            BuildLayout();
            WireEvents();
            TryLoadDefaultDataset();
        }

        private void BuildLayout()
        {
            // Panoul de sus: input file + parametrii din algoritm
            Panel topPanel = new()
            {
                Dock = DockStyle.Top,
                Height = 148,
                Padding = new Padding(12, 10, 12, 8),
                BackColor = Color.White
            };

            TableLayoutPanel topGrid = new()
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };
            topGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            topGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            topGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            // Primul rand cu celectie pentru input json
            FlowLayoutPanel fileRow = new()
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            fileRow.Controls.Add(new Label
            {
                Text = "Fisier date (JSON):",
                AutoSize = true,
                Margin = new Padding(0, 6, 6, 0),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            });

            _txtInputPath.Width = 420;
            _txtInputPath.ReadOnly = true;
            _txtInputPath.BackColor = Color.FromArgb(248, 250, 252);
            fileRow.Controls.Add(_txtInputPath);

            _btnBrowse.Text = "Alege JSON...";
            _btnBrowse.AutoSize = true;
            _btnBrowse.Padding = new Padding(6, 2, 6, 2);
            _btnBrowse.Margin = new Padding(6, 0, 12, 0);
            fileRow.Controls.Add(_btnBrowse);

            _lblDatasetInfo.AutoSize = true;
            _lblDatasetInfo.ForeColor = Color.FromArgb(71, 85, 105);
            _lblDatasetInfo.Margin = new Padding(4, 6, 0, 0);
            _lblDatasetInfo.Text = "Niciun fisier incarcat";
            fileRow.Controls.Add(_lblDatasetInfo);

            // Al doilea rand cu parametrii + rulare / oprire
            FlowLayoutPanel paramRow = new()
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 0)
            };

            _numPopulation.Minimum = 4;
            _numPopulation.Maximum = 1000;
            _numPopulation.Increment = 2;
            _numPopulation.Value = 100;
            _numPopulation.Width = 70;

            _numGenerations.Minimum = 1;
            _numGenerations.Maximum = 10000;
            _numGenerations.Increment = 50;
            _numGenerations.Value = 300;
            _numGenerations.Width = 75;

            _numCrossover.DecimalPlaces = 2;
            _numCrossover.Minimum = 0m;
            _numCrossover.Maximum = 1m;
            _numCrossover.Increment = 0.05m;
            _numCrossover.Value = 0.90m;
            _numCrossover.Width = 68;

            _numMutation.DecimalPlaces = 4;
            _numMutation.Minimum = 0m;
            _numMutation.Maximum = 1m;
            _numMutation.Increment = 0.005m;
            _numMutation.Value = 0.0100m;
            _numMutation.Width = 78;

            _chkAutoMutation.Text = "Auto (1/N)";
            _chkAutoMutation.Checked = true;
            _chkAutoMutation.AutoSize = true;
            _chkAutoMutation.Margin = new Padding(4, 5, 14, 0);
            _numMutation.Enabled = false;

            AddLabeledControl(paramRow, "Populatie:", _numPopulation);
            AddLabeledControl(paramRow, "Generatii:", _numGenerations);
            AddLabeledControl(paramRow, "P(Crossover):", _numCrossover);
            AddLabeledControl(paramRow, "P(Mutatie):", _numMutation);
            paramRow.Controls.Add(_chkAutoMutation);

            _btnRun.Text = "Ruleaza NSGA-II";
            _btnRun.AutoSize = true;
            _btnRun.Padding = new Padding(10, 3, 10, 3);
            _btnRun.BackColor = Color.FromArgb(37, 99, 235);
            _btnRun.ForeColor = Color.White;
            _btnRun.FlatStyle = FlatStyle.Flat;
            _btnRun.FlatAppearance.BorderSize = 0;
            _btnRun.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            paramRow.Controls.Add(_btnRun);

            _btnCancel.Text = "Opreste";
            _btnCancel.AutoSize = true;
            _btnCancel.Padding = new Padding(8, 3, 8, 3);
            _btnCancel.Enabled = false;
            _btnCancel.Margin = new Padding(8, 0, 0, 0);
            paramRow.Controls.Add(_btnCancel);

            // Al treilea rand cu progres + status
            TableLayoutPanel progressRow = new()
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2
            };
            progressRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
            progressRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            _progressBar.Dock = DockStyle.Fill;
            _progressBar.Margin = new Padding(0, 5, 12, 5);
            _lblStatus.Dock = DockStyle.Fill;
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblStatus.ForeColor = Color.FromArgb(51, 65, 85);
            _lblStatus.Text = "Pregatit.";

            progressRow.Controls.Add(_progressBar, 0, 0);
            progressRow.Controls.Add(_lblStatus, 1, 0);

            topGrid.Controls.Add(fileRow, 0, 0);
            topGrid.Controls.Add(paramRow, 0, 1);
            topGrid.Controls.Add(progressRow, 0, 2);
            topPanel.Controls.Add(topGrid);

            // Containerul principal cu date
            SplitContainer mainSplit = new()
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 580,
                Padding = new Padding(10)
            };

            // Panoul din stanga cu plot paretor + tabelul de solutii
            SplitContainer leftSplit = new()
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 370
            };

            Panel plotContainer = new()
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(8)
            };

            FlowLayoutPanel frontToggleBar = new()
            {
                Dock = DockStyle.Top,
                Height = 32,
                FlowDirection = FlowDirection.LeftToRight
            };

            _rbParetoOnly.Text = "Doar frontul pareto (F1)";
            _rbParetoOnly.Checked = true;
            _rbParetoOnly.AutoSize = true;
            _rbParetoOnly.Margin = new Padding(4, 4, 16, 0);

            _rbAllFronts.Text = "Toate fronturile";
            _rbAllFronts.AutoSize = true;
            _rbAllFronts.Margin = new Padding(0, 4, 0, 0);

            frontToggleBar.Controls.Add(_rbParetoOnly);
            frontToggleBar.Controls.Add(_rbAllFronts);

            _paretoPlot.Dock = DockStyle.Fill;
            _paretoPlot.YAxisLabel = TeacherAxisLabel;

            plotContainer.Controls.Add(_paretoPlot);
            plotContainer.Controls.Add(frontToggleBar);

            ConfigureSolutionsGrid();

            leftSplit.Panel1.Controls.Add(plotContainer);
            leftSplit.Panel2.Controls.Add(_dgvSolutions);

            // Panoul din drepata cu vizualizarea orarului
            Panel rightPanel = new()
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(10)
            };

            _lblSelectedSolution.Dock = DockStyle.Top;
            _lblSelectedSolution.Height = 30;
            _lblSelectedSolution.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _lblSelectedSolution.ForeColor = Color.FromArgb(15, 23, 42);
            _lblSelectedSolution.Text = "Selectati o solutie din grafic sau din tabel pentru a vedea orarul";

            TabControl scheduleTabs = new()
            {
                Dock = DockStyle.Fill
            };

            // Tab 1 cu matricea pe saptamani
            TabPage tabWeekly = new("Orar saptamanal (grila)") { BackColor = Color.White };
            FlowLayoutPanel weeklyFilterBar = new()
            {
                Dock = DockStyle.Top,
                Height = 38,
                Padding = new Padding(4, 6, 4, 4)
            };

            _cmbFilterType.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbFilterType.Width = 120;
            _cmbFilterType.Items.AddRange(new object[] { "Semigrupa", "Profesor", "Sala" });
            _cmbFilterType.SelectedIndex = 0;

            _cmbFilterEntity.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbFilterEntity.Width = 240;

            AddLabeledControl(weeklyFilterBar, "Vizualizare dupa:", _cmbFilterType);
            AddLabeledControl(weeklyFilterBar, "Entitate:", _cmbFilterEntity);

            Label conflictLegend = new()
            {
                Text = "Rosu = conflict orar",
                AutoSize = true,
                ForeColor = Color.FromArgb(185, 28, 28),
                Margin = new Padding(12, 6, 0, 0)
            };
            weeklyFilterBar.Controls.Add(conflictLegend);

            ConfigureWeeklyGrid();

            tabWeekly.Controls.Add(_dgvWeeklyGrid);
            tabWeekly.Controls.Add(weeklyFilterBar);

            // Tab 2 cu tabelul cu toate activitatile
            TabPage tabAll = new("Toate activiatile (tabel)") { BackColor = Color.White };
            FlowLayoutPanel allFilterBar = new()
            {
                Dock = DockStyle.Top,
                Height = 38,
                Padding = new Padding(4, 6, 4, 4)
            };

            _cmbYearFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbYearFilter.Width = 150;
            AddLabeledControl(allFilterBar, "Filtru an de studiu:", _cmbYearFilter);

            ConfigureAllActivitiesGrid();

            tabAll.Controls.Add(_dgvAllActivities);
            tabAll.Controls.Add(allFilterBar);

            scheduleTabs.TabPages.Add(tabWeekly);
            scheduleTabs.TabPages.Add(tabAll);

            rightPanel.Controls.Add(scheduleTabs);
            rightPanel.Controls.Add(_lblSelectedSolution);

            mainSplit.Panel1.Controls.Add(leftSplit);
            mainSplit.Panel2.Controls.Add(rightPanel);

            Controls.Add(mainSplit);
            Controls.Add(topPanel);
        }

        private void ConfigureSolutionsGrid()
        {
            _dgvSolutions.Dock = DockStyle.Fill;
            _dgvSolutions.ReadOnly = true;
            _dgvSolutions.AllowUserToAddRows = false;
            _dgvSolutions.AllowUserToDeleteRows = false;
            _dgvSolutions.MultiSelect = false;
            _dgvSolutions.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _dgvSolutions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _dgvSolutions.RowHeadersVisible = false;
            _dgvSolutions.BackgroundColor = Color.White;
            _dgvSolutions.BorderStyle = BorderStyle.FixedSingle;
            _dgvSolutions.AutoGenerateColumns = false;

            _dgvSolutions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SolutionRow.Index), HeaderText = "#", FillWeight = 45 });
            _dgvSolutions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SolutionRow.Front), HeaderText = "Front", FillWeight = 55 });
            _dgvSolutions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SolutionRow.StudentObj), HeaderText = "Studenti", FillWeight = 85 });
            _dgvSolutions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SolutionRow.TeacherObj), HeaderText = "Profesori", FillWeight = 85 });
            _dgvSolutions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SolutionRow.Conflicts), HeaderText = "Conflicte", FillWeight = 75 });
            _dgvSolutions.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(SolutionRow.Crowding), HeaderText = "Crowding", FillWeight = 85 });
        }

        private void ConfigureWeeklyGrid()
        {
            _dgvWeeklyGrid.Dock = DockStyle.Fill;
            _dgvWeeklyGrid.ReadOnly = true;
            _dgvWeeklyGrid.AllowUserToAddRows = false;
            _dgvWeeklyGrid.AllowUserToDeleteRows = false;
            _dgvWeeklyGrid.RowHeadersVisible = false;
            _dgvWeeklyGrid.BackgroundColor = Color.White;
            _dgvWeeklyGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _dgvWeeklyGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            _dgvWeeklyGrid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            _dgvWeeklyGrid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.TopLeft;
            _dgvWeeklyGrid.DefaultCellStyle.Padding = new Padding(4);
            _dgvWeeklyGrid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        }

        private void ConfigureAllActivitiesGrid()
        {
            _dgvAllActivities.Dock = DockStyle.Fill;
            _dgvAllActivities.ReadOnly = true;
            _dgvAllActivities.AllowUserToAddRows = false;
            _dgvAllActivities.AllowUserToDeleteRows = false;
            _dgvAllActivities.RowHeadersVisible = false;
            _dgvAllActivities.BackgroundColor = Color.White;
            _dgvAllActivities.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _dgvAllActivities.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        }

        private void WireEvents()
        {
            _btnBrowse.Click += (_, _) => BrowseForJson();
            _chkAutoMutation.CheckedChanged += (_, _) => UpdateMutationControl();
            _numPopulation.ValueChanged += (_, _) => EnforceEvenPopulation();
            _btnRun.Click += async (_, _) => await RunAlgorithmAsync();
            _btnCancel.Click += (_, _) => _cts?.Cancel();

            _rbParetoOnly.CheckedChanged += (_, _) => RefreshFrontViews();
            _rbAllFronts.CheckedChanged += (_, _) => RefreshFrontViews();

            _paretoPlot.SolutionSelected += (_, chromosome) => SelectSolution(chromosome, fromPlot: true);
            _dgvSolutions.SelectionChanged += (_, _) => OnSolutionsGridSelectionChanged();

            _cmbFilterType.SelectedIndexChanged += (_, _) => PopulateFilterEntities();
            _cmbFilterEntity.SelectedIndexChanged += (_, _) => RenderWeeklySchedule();
            _cmbYearFilter.SelectedIndexChanged += (_, _) => RenderAllActivitiesTable();

            _dgvWeeklyGrid.CellFormatting += OnWeeklyGridCellFormatting;
        }

        private void TryLoadDefaultDataset()
        {
            string defaultPath = Path.Combine(AppContext.BaseDirectory, "Input", "date_orar.json");
            if (File.Exists(defaultPath))
            {
                LoadDataset(defaultPath);
            }
        }

        private void BrowseForJson()
        {
            using OpenFileDialog dialog = new()
            {
                Title = "Selecteaza fisierul de intrare JSON",
                Filter = "Fisiere JSON (*.json)|*.json|Toate fisierele (*.*)|*.*"
            };

            if (DialogResult.OK == dialog.ShowDialog(this))
            {
                LoadDataset(dialog.FileName);
            }
        }

        private void LoadDataset(string path)
        {
            try
            {
                _dateOrar = DateOrar.IncarcaDinFisier(path);
                _txtInputPath.Text = path;
                _lblDatasetInfo.Text =
                    $"{_dateOrar.ProblemSize()} activitati | {_dateOrar.Sali.Count} sali | " +
                    $"{_dateOrar.Profesori.Count} profesori | {_dateOrar.GetSemigroups().Count} semigrupe";

                UpdateMutationControl();
                PopulateYearFilter();
                PopulateFilterEntities();
                _lblStatus.Text = "Date incarcate cu succes";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Nu s-a putut incarca fisierul JSON:\n{ex.Message}",
                    "Eroare incarcare date",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void UpdateMutationControl()
        {
            _numMutation.Enabled = !_chkAutoMutation.Checked;
            if (_chkAutoMutation.Checked && null != _dateOrar && _dateOrar.ProblemSize() > 0)
            {
                decimal autoVal = Math.Clamp(1.0m / _dateOrar.ProblemSize(), _numMutation.Minimum, _numMutation.Maximum);
                _numMutation.Value = Math.Round(autoVal, 4);
            }
        }

        // Trebuie sa ne asiguram ca avem un numar par de populatie pentru crossover sa functioneze corect
        private void EnforceEvenPopulation()
        {
            int val = (int)_numPopulation.Value;
            if (0 != val % 2)
            {
                _numPopulation.Value = Math.Min(_numPopulation.Maximum, val + 1);
            }
        }

        private async Task RunAlgorithmAsync()
        {
            if (null == _dateOrar)
            {
                MessageBox.Show("Incarcati mai intai fisierul JSON cu datele orarului", "Lipsesc datele",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            EnforceEvenPopulation();
            int popSize = (int)_numPopulation.Value;
            int generations = (int)_numGenerations.Value;
            double crossoverProb = (double)_numCrossover.Value;
            double mutationProb = _chkAutoMutation.Checked
                ? 1.0 / _dateOrar.ProblemSize()
                : (double)_numMutation.Value;

            SetRunningState(true, generations);
            _cts = new CancellationTokenSource();

            Progress<int> progress = new(gen =>
            {
                _progressBar.Value = Math.Min(gen, _progressBar.Maximum);
                _lblStatus.Text = $"Rulare NSGA-II: generatia {gen} / {generations}...";
            });

            DateOrar dataset = _dateOrar;
            CancellationToken token = _cts.Token;

            try
            {
                List<Population> fronts = await Task.Run(() =>
                {
                    EvolutionaryAlgorithm algo = new(
                        dataset,
                        popSize,
                        dataset.ProblemSize(),
                        crossoverProb,
                        mutationProb);

                    Population finalPopulation = algo.Compute(generations, progress, token);
                    List<Population> sortedFronts = finalPopulation.FastNonDominatedSort();

                    Operations ops = new(crossoverProb, mutationProb, popSize, dataset.ProblemSize());
                    foreach (Population front in sortedFronts)
                    {
                        ops.CrowdingDistanceAssignment(front);
                    }

                    return sortedFronts;
                }, token);

                _fronts = fronts;
                RefreshFrontViews();

                int paretoCount = _fronts.Count > 0 ? _fronts[0].Size() : 0;
                int zeroConflictPareto = _fronts.Count > 0
                    ? _fronts[0].Chromosomes.Count(c => 0 == c.NoOfConflicts)
                    : 0;

                _lblStatus.Text =
                    $"Finalizat: {paretoCount} solutii pe Frontul Pareto ({zeroConflictPareto} fara conflicte), " +
                    $"{_fronts.Count} fronturi in total.";

                // Selecteaza automat prima soluție Pareto (cele mai putine conflicte, dupa cele mai putine intervale libere pentru studenti)
                if (_fronts.Count > 0 && _fronts[0].Chromosomes.Count > 0)
                {
                    Chromosome best = _fronts[0].Chromosomes
                        .OrderBy(c => c.NoOfConflicts)
                        .ThenBy(c => c.Fitness.StudentObjective)
                        .First();
                    SelectSolution(best, fromPlot: false);
                }
            }
            catch (OperationCanceledException)
            {
                _lblStatus.Text = "Executia a fost oprita de utilizator";
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Eroare in timpul executiei";
                MessageBox.Show($"A aparut o eroare:\n{ex.Message}", "Eroare NSGA-II",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _cts.Dispose();
                _cts = null;
                SetRunningState(false, generations);
            }
        }

        private void SetRunningState(bool running, int generations)
        {
            _btnRun.Enabled = !running;
            _btnBrowse.Enabled = !running;
            _btnCancel.Enabled = running;
            _numPopulation.Enabled = !running;
            _numGenerations.Enabled = !running;
            _numCrossover.Enabled = !running;
            _chkAutoMutation.Enabled = !running;
            _numMutation.Enabled = !running && !_chkAutoMutation.Checked;

            _progressBar.Maximum = Math.Max(1, generations);
            _progressBar.Value = 0;
        }

        private void RefreshFrontViews()
        {
            bool showAll = _rbAllFronts.Checked;
            _paretoPlot.SetData(_fronts, showAll);

            List<SolutionRow> rows = new();
            int frontLimit = showAll ? _fronts.Count : Math.Min(1, _fronts.Count);
            int rowNumber = 1;

            for (int f = 0; f < frontLimit; ++f)
            {
                IEnumerable<Chromosome> ordered = _fronts[f].Chromosomes
                    .OrderBy(c => c.Fitness.StudentObjective)
                    .ThenBy(c => c.Fitness.Teacherobjective);

                foreach (Chromosome c in ordered)
                {
                    rows.Add(new SolutionRow
                    {
                        Index = rowNumber++,
                        Front = f + 1,
                        StudentObj = c.Fitness.StudentObjective,
                        TeacherObj = c.Fitness.Teacherobjective,
                        Conflicts = c.NoOfConflicts,
                        Crowding = double.IsPositiveInfinity(c.CrowdingDistance)
                            ? "inf"
                            : $"{c.CrowdingDistance:0.###}",
                        Chromosome = c
                    });
                }
            }

            _syncingSelection = true;
            _dgvSolutions.DataSource = rows;
            _syncingSelection = false;

            if (null != _selectedChromosome)
            {
                SelectSolution(_selectedChromosome, fromPlot: false);
            }
        }

        private void OnSolutionsGridSelectionChanged()
        {
            if (_syncingSelection || 0 == _dgvSolutions.SelectedRows.Count)
                return;

            if (_dgvSolutions.SelectedRows[0].DataBoundItem is SolutionRow row)
            {
                SelectSolution(row.Chromosome, fromPlot: false);
            }
        }

        private void SelectSolution(Chromosome chromosome, bool fromPlot)
        {
            _selectedChromosome = chromosome;
            _paretoPlot.SelectChromosome(chromosome);

            if (fromPlot)
            {
                _syncingSelection = true;
                for (int i = 0; i < _dgvSolutions.Rows.Count; ++i)
                {
                    if (_dgvSolutions.Rows[i].DataBoundItem is SolutionRow row &&
                        ReferenceEquals(row.Chromosome, chromosome))
                    {
                        _dgvSolutions.ClearSelection();
                        _dgvSolutions.Rows[i].Selected = true;
                        _dgvSolutions.FirstDisplayedScrollingRowIndex = i;
                        break;
                    }
                }
                _syncingSelection = false;
            }

            _lblSelectedSolution.Text =
                $"Solutie selectata - front {chromosome.Rank} | " +
                $"Studenti: {chromosome.Fitness.StudentObjective:0.##} | " +
                $"Profesori: {chromosome.Fitness.Teacherobjective:0.##} | " +
                $"Conflicte: {chromosome.NoOfConflicts}";

            RenderWeeklySchedule();
            RenderAllActivitiesTable();
        }

        private void PopulateFilterEntities()
        {
            if (null == _dateOrar)
                return;

            ScheduleFilterType filterType = GetSelectedFilterType();
            List<EntityOption> options = TimetableBuilder.GetFilterOptions(_dateOrar, filterType);
            _cmbFilterEntity.DataSource = options;
            RenderWeeklySchedule();
        }

        private void PopulateYearFilter()
        {
            if (null == _dateOrar)
                return;

            _cmbYearFilter.Items.Clear();
            _cmbYearFilter.Items.Add("Toti anii");
            foreach (int an in _dateOrar.AniStudiu.OrderBy(a => a))
            {
                _cmbYearFilter.Items.Add($"Anul {an}");
            }
            _cmbYearFilter.SelectedIndex = 0;
        }

        private void RenderWeeklySchedule()
        {
            if (null == _dateOrar || null == _selectedChromosome)
                return;

            if (_cmbFilterEntity.SelectedItem is not EntityOption selectedEntity)
                return;

            WeeklyGridResult result = TimetableBuilder.BuildWeeklyGrid(
                _dateOrar,
                _selectedChromosome,
                GetSelectedFilterType(),
                selectedEntity.Id);

            _currentConflicts = result.ConflictCells;
            _dgvWeeklyGrid.DataSource = result.Table;

            if (_dgvWeeklyGrid.Columns.Count > 0)
            {
                _dgvWeeklyGrid.Columns[0].FillWeight = 60;
                _dgvWeeklyGrid.Columns[0].DefaultCellStyle.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                _dgvWeeklyGrid.Columns[0].DefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            }
        }

        private void RenderAllActivitiesTable()
        {
            if (null == _dateOrar || null == _selectedChromosome)
                return;

            int? yearFilter = null;
            if (_cmbYearFilter.SelectedIndex > 0)
            {
                List<int> sortedYears = _dateOrar.AniStudiu.OrderBy(a => a).ToList();
                yearFilter = sortedYears[_cmbYearFilter.SelectedIndex - 1];
            }

            _dgvAllActivities.DataSource = TimetableBuilder.BuildAllActivitiesTable(
                _dateOrar,
                _selectedChromosome,
                yearFilter);
        }

        private void OnWeeklyGridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex <= 0)
                return;

            if (_currentConflicts.Contains((e.RowIndex, e.ColumnIndex)))
            {
                e.CellStyle!.BackColor = Color.FromArgb(254, 226, 226);
                e.CellStyle.ForeColor = Color.FromArgb(153, 27, 27);
            }
        }

        private ScheduleFilterType GetSelectedFilterType()
        {
            return _cmbFilterType.SelectedIndex switch
            {
                1 => ScheduleFilterType.Profesor,
                2 => ScheduleFilterType.Sala,
                _ => ScheduleFilterType.Semigrupa
            };
        }

        private static void AddLabeledControl(FlowLayoutPanel panel, string labelText, Control control)
        {
            panel.Controls.Add(new Label
            {
                Text = labelText,
                AutoSize = true,
                Margin = new Padding(0, 6, 4, 0)
            });

            control.Margin = new Padding(0, 2, 14, 0);
            panel.Controls.Add(control);
        }
    }
}