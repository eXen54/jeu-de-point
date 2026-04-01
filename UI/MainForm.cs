using System.Windows.Forms;
using Jeu_de_point.Data;
using Jeu_de_point.GameLogic;
using Jeu_de_point.Repositories;
using Jeu_de_point.UI.Controls;
using Jeu_de_point.UI.Forms;
using Jeu_de_point.Models;

namespace Jeu_de_point.UI
{
    public class MainForm : Form
    {
        private GameEngine? _engine;
        private readonly AppDbContext _dbContext;
        private readonly GameRepository _gameRepo;
        private readonly PlayerRepository _playerRepo;
        private readonly MoveRepository _moveRepo;

        // Contrôles UI
        private BoardPanel _boardPanel = new();
        private CanonControl _canonControl = new();
        private Panel _topPanel = new();
        private Label _lblCurrentPlayer = new();
        private Label _lblScore = new();
        private Label _lblMessage = new();
        private Label _lblCanonPos = new();
        private Button _btnNewGame = new();
        private Button _btnLoadGame = new();
        private Button _btnSaveGame = new();
        private RadioButton _rbPlace = new();
        private RadioButton _rbCanon = new();

        private bool _canonModeActive = false;

        public MainForm(AppDbContext dbContext)
        {
            _dbContext = dbContext;
            _gameRepo = new GameRepository(dbContext);
            _playerRepo = new PlayerRepository(dbContext);
            _moveRepo = new MoveRepository(dbContext);

            Text = "Jeu de Points avec Canon";
            Size = new System.Drawing.Size(980, 800);
            MinimumSize = new System.Drawing.Size(850, 600);
            BackColor = System.Drawing.Color.White;
            StartPosition = FormStartPosition.CenterScreen;

            BuildUI();
        }

        private void BuildUI()
        {
            // ── Panneau supérieur ───────────────────────────────────────────────────
            _topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 150,
                BackColor = System.Drawing.Color.FromArgb(240, 240, 240),
                Padding = new Padding(10)
            };

            var titleLabel = new Label
            {
                Text = "Jeu de Points\navec Canon",
                ForeColor = System.Drawing.Color.Black,
                Font = new System.Drawing.Font("Segoe UI", 13f, System.Drawing.FontStyle.Bold),
                Left = 10,
                Top = 10,
                Width = 160,
                Height = 50,
                TextAlign = System.Drawing.ContentAlignment.TopLeft
            };

            _lblCurrentPlayer = new Label
            {
                Text = "Tour de : -",
                ForeColor = System.Drawing.Color.Black,
                Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Bold),
                Left = 200,
                Top = 10,
                Width = 180,
                Height = 24
            };

            _lblScore = new Label
            {
                Text = "Score : 0 - 0",
                ForeColor = System.Drawing.Color.Black,
                Font = new System.Drawing.Font("Segoe UI", 9f),
                Left = 200,
                Top = 40,
                Width = 180,
                Height = 20
            };

            _lblCanonPos = new Label
            {
                Text = "Canon : colonne -",
                ForeColor = System.Drawing.Color.DimGray,
                Font = new System.Drawing.Font("Segoe UI", 8.5f),
                Left = 200,
                Top = 70,
                Width = 180,
                Height = 18
            };

            // ── Mode de jeu ───────────────────────────────────────────────────────
            var lblMode = new Label
            {
                Text = "Action du tour :",
                ForeColor = System.Drawing.Color.Black,
                Left = 400,
                Top = 10,
                Width = 140,
                Height = 18,
                Font = new System.Drawing.Font("Segoe UI", 9f)
            };

            _rbPlace = new RadioButton
            {
                Text = "Placer (clic)",
                ForeColor = System.Drawing.Color.Black,
                Left = 400,
                Top = 35,
                Width = 140,
                Height = 22,
                Checked = true,
                Font = new System.Drawing.Font("Segoe UI", 9f)
            };
            _rbPlace.CheckedChanged += (s, e) =>
            {
                if (_rbPlace.Checked) { _canonModeActive = false; UpdateUI(); }
            };

            _rbCanon = new RadioButton
            {
                Text = "Utiliser le canon",
                ForeColor = System.Drawing.Color.Black,
                Left = 400,
                Top = 60,
                Width = 140,
                Height = 22,
                Font = new System.Drawing.Font("Segoe UI", 9f)
            };
            _rbCanon.CheckedChanged += (s, e) =>
            {
                if (_rbCanon.Checked) { _canonModeActive = true; UpdateUI(); }
            };

            // ── CanonControl ──────────────────────────────────────────────────────
            _canonControl = new CanonControl
            {
                Left = 560,
                Top = 10,
                ForeColor = System.Drawing.Color.Black,
                BackColor = System.Drawing.Color.White
            };
            _canonControl.OnCanonFire += CanonFireAsync;

            // ── Message ───────────────────────────────────────────────────────────
            _lblMessage = new Label
            {
                Text = "Démarrez une nouvelle partie.",
                ForeColor = System.Drawing.Color.DimGray,
                Font = new System.Drawing.Font("Segoe UI", 8.5f),
                Left = 10,
                Top = 105,
                Width = 500,
                Height = 40,
                AutoSize = false
            };

            // ── Bouton nouvelle partie ────────────────────────────────────────────
            _btnNewGame = new Button
            {
                Text = "Nouvelle Partie",
                Left = 10,
                Top = 60,
                Width = 160,
                Height = 36,
                BackColor = System.Drawing.Color.Black,
                ForeColor = System.Drawing.Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Bold)
            };
            _btnNewGame.FlatAppearance.BorderSize = 0;
            _btnNewGame.Click += async (s, e) => await StartNewGameAsync();

            // ── Bouton charger partie ────────────────────────────────────────────
            _btnLoadGame = new Button
            {
                Text = "Charger Partie",
                Left = 10,
                Top = 105,
                Width = 160,
                Height = 36,
                BackColor = System.Drawing.Color.Black,
                ForeColor = System.Drawing.Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Bold)
            };
            _btnLoadGame.FlatAppearance.BorderSize = 0;
            _btnLoadGame.Click += async (s, e) => await LoadGameRequestAsync();

            // ── Bouton sauvegarder partie ─────────────────────────────────────────
            _btnSaveGame = new Button
            {
                Text = "Sauvegarder",
                Left = 750,
                Top = 75,
                Width = 160,
                Height = 36,
                BackColor = System.Drawing.Color.DarkBlue,
                ForeColor = System.Drawing.Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new System.Drawing.Font("Segoe UI", 10f, System.Drawing.FontStyle.Bold),
                Enabled = false
            };
            _btnSaveGame.FlatAppearance.BorderSize = 0;
            _btnSaveGame.Click += async (s, e) => await SaveGameRequestAsync();

            // Ajustement Message 
            _lblMessage.Left = 180;
            _lblMessage.Top = 105;
            _lblMessage.Width = 330;

            _topPanel.Controls.AddRange(new Control[]
            {
                titleLabel, _lblCurrentPlayer, _lblScore, _lblCanonPos,
                lblMode, _rbPlace, _rbCanon,
                _canonControl, _lblMessage, _btnNewGame, _btnLoadGame, _btnSaveGame
            });

            // ── Zone du plateau (scrollable) ──────────────────────────────────────
            var scrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = System.Drawing.Color.White
            };

            _boardPanel = new BoardPanel { Left = 10, Top = 10 };
            _boardPanel.OnIntersectionClicked += async (row, col) => await OnBoardClickAsync(row, col);
            _boardPanel.OnCanonMoved += async col => await OnCanonMovedAsync(col);

            scrollPanel.Controls.Add(_boardPanel);
            Controls.Add(scrollPanel);
            Controls.Add(_topPanel);

            UpdateUI();
        }

        // Séparateur horizontal (supprimé car non nécessaire en mode horizontal)
        private void Separator(int left, int top) { }

        // ─────────────────────────────────────────────────────────────────────────
        //  Démarrage d'une nouvelle partie
        // ─────────────────────────────────────────────────────────────────────────

        private async Task StartNewGameAsync()
        {
            using var setup = new GameSetupForm();
            if (setup.ShowDialog(this) != DialogResult.OK) return;

            _engine = new GameEngine(_gameRepo, _playerRepo, _moveRepo);

            _engine.OnMessage += msg => SafeInvoke(() => _lblMessage.Text = msg);
            _engine.OnPointPlaced += (r, c, p) => SafeInvoke(() => { _boardPanel.RefreshBoard(); UpdateUI(); });
            _engine.OnPointDestroyed += (r, c) => SafeInvoke(() => { _boardPanel.RefreshBoard(); UpdateUI(); });
            _engine.OnLineTraced += line => SafeInvoke(() =>
            {
                _engine.State.Lines.Add(line);
                _boardPanel.RefreshBoard();
                UpdateUI();
            });
            _engine.OnGameOver += wNum => SafeInvoke(() =>
            {
                var w = _engine.Players.FirstOrDefault(p => p.PlayerNumber == wNum);
                MessageBox.Show(
                    $"Partie terminée !\nVainqueur : {w?.Name ?? "?"}\nScore final : {w?.Score}",
                    "Fin de partie", MessageBoxButtons.OK, MessageBoxIcon.Information);
                UpdateUI();
            });

            await _engine.StartNewGameAsync(setup.BoardSize, setup.Player1Name, setup.Player2Name);

            _boardPanel.SetEngine(_engine);
            _canonControl.SetBoardSize(setup.BoardSize);
            _rbPlace.Checked = true;
            _lblMessage.Text = "Partie démarrée ! Cliquez sur le plateau pour jouer.";
            UpdateUI();
        }

        private async Task LoadGameRequestAsync()
        {
            try
            {
                var games = await _gameRepo.GetAllGamesAsync();
                if (games.Count == 0)
                {
                    MessageBox.Show("Aucune partie sauvegardée trouvée.", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using var loadForm = new LoadGameForm(games);
                if (loadForm.ShowDialog(this) != DialogResult.OK) return;

                _engine = new GameEngine(_gameRepo, _playerRepo, _moveRepo);

                _engine.OnMessage += msg => SafeInvoke(() => _lblMessage.Text = msg);
                _engine.OnPointPlaced += (r, c, p) => SafeInvoke(() => { _boardPanel.RefreshBoard(); UpdateUI(); });
                _engine.OnPointDestroyed += (r, c) => SafeInvoke(() => { _boardPanel.RefreshBoard(); UpdateUI(); });
                _engine.OnLineTraced += line => SafeInvoke(() =>
                {
                    _engine.State.Lines.Add(line);
                    _boardPanel.RefreshBoard();
                    UpdateUI();
                });
                _engine.OnGameOver += wNum => SafeInvoke(() =>
                {
                    var w = _engine.Players.FirstOrDefault(p => p.PlayerNumber == wNum);
                    MessageBox.Show(
                        $"Partie terminée !\nVainqueur : {w?.Name ?? "?"}\nScore final : {w?.Score}",
                        "Fin de partie", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    UpdateUI();
                });

                await _engine.LoadGameAsync(loadForm.SelectedGameId);
                _boardPanel.SetEngine(_engine);
                _canonControl.SetBoardSize(_engine.State.BoardSize);
                _rbPlace.Checked = true;
                _lblMessage.Text = $"Partie n°{loadForm.SelectedGameId} chargée avec succès.";
                UpdateUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors du chargement : {ex.Message}", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task SaveGameRequestAsync()
        {
            if (_engine == null) return;
            try
            {
                await _engine.SaveGameAsync();
                MessageBox.Show("Partie sauvegardée avec succès !", "Sauvegarde", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _lblMessage.Text = "Partie sauvegardée.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de la sauvegarde : {ex.Message}", "Erreur", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_engine != null && _engine.State.Status == GameStatus.InProgress)
            {
                // Joueur 1 (Flèches Haut/Bas pour bouger sur l'axe Y/lignes)
                if (keyData == Keys.Down)
                {
                    _ = HandleKeyboardCanonMoveAsync(1, -1);
                    return true;
                }
                if (keyData == Keys.Up)
                {
                    _ = HandleKeyboardCanonMoveAsync(1, 1);
                    return true;
                }

                // Joueur 2 (Pavé numérique : 2 = bas, 8 = haut)
                if (keyData == Keys.NumPad2)
                {
                    _ = HandleKeyboardCanonMoveAsync(2, -1);
                    return true;
                }
                if (keyData == Keys.NumPad8)
                {
                    _ = HandleKeyboardCanonMoveAsync(2, 1);
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private async Task HandleKeyboardCanonMoveAsync(int playerNumber, int delta)
        {
            if (_engine == null || _engine.State.Status == GameStatus.Finished) return;

            int currentRow = playerNumber == 1 ? _engine.Canon1Pos : _engine.Canon2Pos;
            int newRow = currentRow + delta;

            if (newRow >= 0 && newRow < _engine.State.BoardSize)
            {
                await _engine.MovePlayerCanonAsync(playerNumber, newRow);
                SafeInvoke(() =>
                {
                    _boardPanel.RefreshBoard();
                    UpdateUI();
                });
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Handlers d'actions
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>Le joueur clique sur une intersection pour poser un point.</summary>
        private async Task OnBoardClickAsync(int row, int col)
        {
            if (_engine == null) return;
            if (_engine.State.Status == GameStatus.Finished) return;
            if (_canonModeActive) return;

            bool ok = await _engine.PlacePointAsync(row, col);
            if (!ok) _lblMessage.Text = "Case déjà occupée.";
            UpdateUI();
        }

        /// <summary>Le joueur clique sur le bord du plateau pour déplacer son canon.</summary>
        private async Task OnCanonMovedAsync(int col)
        {
            if (_engine == null) return;
            if (_engine.State.Status == GameStatus.Finished) return;

            await _engine.MoveCanonAsync(col);
            _boardPanel.RefreshBoard();
            UpdateUI();
        }

        /// <summary>Le joueur appuie sur "Tirer !" avec la puissance choisie.</summary>
        private async Task CanonFireAsync(int power)
        {
            if (_engine == null) return;
            if (_engine.State.Status == GameStatus.Finished) return;
            if (!_canonModeActive) return;

            // Désactiver les contrôles pendant l'animation
            _canonControl.SetEnabled(false);

            bool ok = await _engine.CanonShootAsync(power);
            if (!ok) _lblMessage.Text = "Tir invalide.";

            _rbPlace.Checked = true;
            _boardPanel.RefreshBoard();
            UpdateUI();
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Mise à jour de l'interface
        // ─────────────────────────────────────────────────────────────────────────

        private void UpdateUI()
        {
            if (_engine == null)
            {
                _lblCurrentPlayer.Text = "Tour de : -";
                _lblScore.Text = "Score : - vs -";
                _lblCanonPos.Text = "Canon : -";
                _canonControl.SetEnabled(false);
                return;
            }

            var current = _engine.CurrentPlayer;
            _lblCurrentPlayer.Text = $"Tour de : {current.Name}";

            var p1 = _engine.Players.ElementAtOrDefault(0);
            var p2 = _engine.Players.ElementAtOrDefault(1);
            _lblScore.Text = $"Score :  {p1?.Name} {p1?.Score}  –  {p2?.Score} {p2?.Name}";

            int canonRow = current.PlayerNumber == 1 ? _engine.Canon1Pos : _engine.Canon2Pos;
            string side = current.PlayerNumber == 1 ? "gauche" : "droite";
            _lblCanonPos.Text = $"Canon ({side}) : ligne {canonRow}";

            bool gameOn = _engine.State.Status == GameStatus.InProgress;
            _canonControl.SetEnabled(_canonModeActive && gameOn);
            _rbPlace.Enabled = gameOn;
            _rbCanon.Enabled = gameOn;
            _btnSaveGame.Enabled = true;

            _boardPanel.RefreshBoard();
        }

        // Thread-safe invoke pour les callbacks du moteur
        private void SafeInvoke(Action a)
        {
            if (InvokeRequired) Invoke(a);
            else a();
        }
    }
}