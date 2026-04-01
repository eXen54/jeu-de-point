using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Jeu_de_point.GameLogic;
using Jeu_de_point.Models;

namespace Jeu_de_point.UI.Controls
{
    /// <summary>
    /// Plateau de jeu : grille, points, lignes tracées, un canon par joueur
    /// déplaçable par clic sur le bord, animation du projectile.
    /// </summary>
    public class BoardPanel : Panel
    {
        private GameEngine? _engine;
        private readonly int _cellSize = 40;
        private readonly int _marginLeft = 70;  // espace bord gauche (canon J1)
        private readonly int _marginRight = 70; // espace bord droit (canon J2)
        private readonly int _marginTop = 40;   // espace supérieur (numéros y)
        private readonly int _marginBot = 40;   // espace inférieur (numéros x)

        // ── Couleurs ──────────────────────────────────────────────────────────────
        private readonly Color P1Color = Color.Red;
        private readonly Color P2Color = Color.Green;
        private readonly Color GridColor = Color.DarkGray;
        private readonly Color Line1Color = Color.FromArgb(255, 120, 120);
        private readonly Color Line2Color = Color.FromArgb(120, 255, 120);
        private readonly Color Canon1Color = Color.DarkRed;
        private readonly Color Canon2Color = Color.DarkGreen;
        private readonly Color BallColor = Color.Black;

        // ── Animation projectile ──────────────────────────────────────────────────
        private bool _animating = false;
        private float _ballRowFloat = 0;       // ligne (pixel Y)
        private float _ballColFloat = 0;       // position X continue
        private int _ballTargetCol = 0;
        private int _ballDirection = 1;        // +1 vers la droite, -1 vers la gauche
        private System.Windows.Forms.Timer? _animTimer;
        private Func<Task>? _animCallback;

        // ── Événements ────────────────────────────────────────────────────────────
        /// <summary>Déclenché quand le joueur clique pour déplacer son canon.</summary>
        public event Func<int, Task>? OnCanonMoved;
        /// <summary>Déclenché quand le joueur clique sur une intersection.</summary>
        public event Action<int, int>? OnIntersectionClicked;

        public BoardPanel()
        {
            DoubleBuffered = true;
            BackColor = Color.White;
        }

        public void SetEngine(GameEngine engine)
        {
            _engine = engine;

            // Brancher l'événement d'animation du moteur
            _engine.OnCanonFired -= HandleCanonFired;
            _engine.OnCanonFired += HandleCanonFired;

            RecalcSize();
            Invalidate();
        }

        private void RecalcSize()
        {
            if (_engine == null) return;
            int n = _engine.State.BoardSize;
            Width = _marginLeft + _marginRight + _cellSize * (n - 1);
            Height = _marginTop + _marginBot + _cellSize * (n - 1);
        }

        // ── Conversion coordonnées ────────────────────────────────────────────────
        private int ColToX(int col) => _marginLeft + col * _cellSize;
        private int RowToY(int row)
        {
            int n = _engine?.State.BoardSize ?? 10;
            return _marginTop + (n - 1 - row) * _cellSize;
        }
        private int CanonXLeft() => _marginLeft / 2;                  // centre du canon J1 (gauche)
        private int CanonXRight() => Width - _marginRight / 2;        // centre du canon J2 (droite)

        // ─────────────────────────────────────────────────────────────────────────
        //  Dessin
        // ─────────────────────────────────────────────────────────────────────────
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_engine == null) return;

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int n = _engine.State.BoardSize;

            DrawGrid(g, n);
            DrawCoordinates(g, n);
            DrawTracedLines(g);
            DrawPoints(g, n);
            DrawCanon(g, n);

            if (_animating)
                DrawBall(g);
        }

        private void DrawGrid(Graphics g, int n)
        {
            using var pen = new Pen(GridColor, 1f);
            for (int i = 0; i < n; i++)
            {
                g.DrawLine(pen, ColToX(i), RowToY(0), ColToX(i), RowToY(n - 1));
                g.DrawLine(pen, ColToX(0), RowToY(i), ColToX(n - 1), RowToY(i));
            }
        }

        private void DrawCoordinates(Graphics g, int n)
        {
            using var font = new Font("Segoe UI", 8f);
            using var brush = new SolidBrush(GridColor);
            for (int i = 0; i < n; i++)
            {
                // X (col) affiché en bas
                g.DrawString(i.ToString(), font, brush, ColToX(i) - 5, Height - _marginBot + 10);
                // Y (row) affiché à gauche (légèrement décalé pour le canon)
                g.DrawString(i.ToString(), font, brush, ColToX(0) - 20, RowToY(i) - 7);
            }
        }

        private void DrawTracedLines(Graphics g)
        {
            if (_engine == null) return;
            foreach (var line in _engine.State.Lines)
            {
                var player = _engine.Players.FirstOrDefault(p => p.Id == line.PlayerId);
                var color = player?.PlayerNumber == 1 ? Line1Color : Line2Color;
                using var pen = new Pen(color, 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLine(pen,
                    ColToX(line.StartCol), RowToY(line.StartRow),
                    ColToX(line.EndCol), RowToY(line.EndRow));
            }
        }

        private void DrawPoints(Graphics g, int n)
        {
            if (_engine == null) return;
            int radius = _cellSize / 3;
            for (int row = 0; row < n; row++)
                for (int col = 0; col < n; col++)
                {
                    int cell = _engine.Board[row, col];
                    if (cell == 0) continue;

                    int cx = ColToX(col), cy = RowToY(row);
                    var color = cell == 1 ? P1Color : P2Color;

                    using var fill = new SolidBrush(color);
                    g.FillEllipse(fill, cx - radius, cy - radius, radius * 2, radius * 2);

                    if (_engine.Traced[row, col])
                    {
                        using var wp = new Pen(Color.White, 2f);
                        int ir = radius / 2;
                        g.DrawEllipse(wp, cx - ir, cy - ir, ir * 2, ir * 2);
                    }
                }
        }

        /// <summary>
        /// Dessine un seul canon par joueur à la position actuelle (Canon1Pos / Canon2Pos).
        /// Le canon est cliquable : clic gauche sur un autre emplacement du bord déplace le canon.
        /// </summary>
        private void DrawCanon(Graphics g, int n)
        {
            if (_engine == null) return;

            int c1 = _engine.Canon1Pos;
            int c2 = _engine.Canon2Pos;

            // ── J1 à gauche ────────────────────────────────────────────────────────
            DrawOneCanon(g,
                cx: CanonXLeft(),
                cy: RowToY(c1),
                color: Canon1Color,
                pointRight: true); // Tire vers la droite

            // Nom du joueur
            using var f = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            using var b1 = new SolidBrush(Canon1Color);
            using var b2 = new SolidBrush(Canon2Color);
            string p1 = _engine.Players.ElementAtOrDefault(0)?.Name ?? "J1";
            string p2 = _engine.Players.ElementAtOrDefault(1)?.Name ?? "J2";
            // Dessiner le nom verticalement ou de côté
            g.DrawString($"▶ {p1}", f, b1, 4, Height - 20);

            // ── J2 à droite ─────────────────────────────────────────────────────────
            DrawOneCanon(g,
                cx: CanonXRight(),
                cy: RowToY(c2),
                color: Canon2Color,
                pointRight: false); // Tire vers la gauche
            g.DrawString($"◀ {p2}", f, b2, Width - 60, Height - 20);

            // Indicateur de ligne cible (tiret sous/sur le canon actif)
            int currentRow = _engine.CurrentPlayer.PlayerNumber == 1 ? c1 : c2;
            using var indPen = new Pen(Color.Black, 2f);
            if (_engine.CurrentPlayer.PlayerNumber == 1)
                g.DrawLine(indPen, CanonXLeft() + 26, RowToY(c1) - 10, CanonXLeft() + 26, RowToY(c1) + 10);
            else
                g.DrawLine(indPen, CanonXRight() - 26, RowToY(c2) - 10, CanonXRight() - 26, RowToY(c2) + 10);
        }

        private void DrawOneCanon(Graphics g, int cx, int cy, Color color, bool pointRight)
        {
            int bodyW = 24, bodyH = 16, nozzleW = 12, nozzleH = 9, wheelR = 5;

            using var fill = new SolidBrush(color);
            using var dark = new SolidBrush(Color.FromArgb(
                Math.Max(0, color.R - 80),
                Math.Max(0, color.G - 80),
                Math.Max(0, color.B - 80)));
            using var pen = new Pen(Color.FromArgb(60, 0, 0, 0), 1f);

            if (pointRight)
            {
                // Corps
                var body = new Rectangle(cx, cy - bodyH / 2, bodyW, bodyH);
                g.FillRectangle(fill, body);
                g.DrawRectangle(pen, body);
                // Bouche (droite)
                var nozzle = new Rectangle(cx + bodyW, cy - nozzleH / 2, nozzleW, nozzleH);
                g.FillRectangle(dark, nozzle);
                g.DrawRectangle(pen, nozzle);
                // Roues (gauche)
                g.FillEllipse(dark, cx + wheelR - 3, cy - bodyH / 2 - wheelR, wheelR * 2, wheelR * 2);
                g.FillEllipse(dark, cx + wheelR - 3, cy + bodyH / 2 - wheelR, wheelR * 2, wheelR * 2);
            }
            else
            {
                // Corps
                var body = new Rectangle(cx - bodyW, cy - bodyH / 2, bodyW, bodyH);
                g.FillRectangle(fill, body);
                g.DrawRectangle(pen, body);
                // Bouche (gauche)
                var nozzle = new Rectangle(cx - bodyW - nozzleW, cy - nozzleH / 2, nozzleW, nozzleH);
                g.FillRectangle(dark, nozzle);
                g.DrawRectangle(pen, nozzle);
                // Roues (droite)
                g.FillEllipse(dark, cx - wheelR * 2 - 3, cy - bodyH / 2 - wheelR, wheelR * 2, wheelR * 2);
                g.FillEllipse(dark, cx - wheelR * 2 - 3, cy + bodyH / 2 - wheelR, wheelR * 2, wheelR * 2);
            }
        }

        private void DrawBall(Graphics g)
        {
            int n = _engine?.State.BoardSize ?? 10;
            int ballR = 7;
            float bx = _marginLeft + _ballColFloat * _cellSize; // Conversion depuis _ballColFloat
            float by = RowToY((int)_ballRowFloat); // Conversion depuis _ballRowFloat

            using var fill = new SolidBrush(BallColor);
            using var glow = new SolidBrush(Color.FromArgb(80, 100, 100, 100));

            // Halo
            g.FillEllipse(glow, bx - ballR - 3, by - ballR - 3, (ballR + 3) * 2, (ballR + 3) * 2);
            // Balle
            g.FillEllipse(fill, bx - ballR, by - ballR, ballR * 2, ballR * 2);
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Animation du projectile
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Appelé par GameEngine.OnCanonFired.
        /// Lance une animation de la balle, de startCol vers targetCol sur la ligne courante.
        /// </summary>
        private void HandleCanonFired(int row, int startCol, int targetCol,
                                      int direction, Func<Task> onDone)
        {
            if (InvokeRequired)
            {
                Invoke(() => HandleCanonFired(row, startCol, targetCol, direction, onDone));
                return;
            }

            _animating = true;
            _ballRowFloat = row;
            _ballColFloat = startCol == -1 ? -0.5f : _engine!.State.BoardSize - 0.5f;
            _ballTargetCol = targetCol;
            _ballDirection = direction;
            _animCallback = onDone;

            _animTimer?.Stop();
            _animTimer?.Dispose();

            _animTimer = new System.Windows.Forms.Timer { Interval = 16 }; // ~60 fps
            _animTimer.Tick += AnimTick;
            _animTimer.Start();
        }

        private void AnimTick(object? sender, EventArgs e)
        {
            float speed = 0.18f; // cases par tick
            _ballColFloat += speed * _ballDirection;

            bool arrived = _ballDirection > 0
                ? _ballColFloat >= _ballTargetCol
                : _ballColFloat <= _ballTargetCol;

            if (arrived)
            {
                _ballColFloat = _ballTargetCol;
                Invalidate();

                _animTimer!.Stop();
                _animTimer.Dispose();
                _animTimer = null;

                // Bref flash sur la case cible, puis terminer
                var flashTimer = new System.Windows.Forms.Timer { Interval = 120 };
                flashTimer.Tick += (s, ea) =>
                {
                    flashTimer.Stop();
                    flashTimer.Dispose();
                    _animating = false;
                    Invalidate();
                    var cb = _animCallback; if (cb != null) Task.Run(() => cb());
                };
                flashTimer.Start();
            }
            else
            {
                Invalidate();
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Gestion des clics
        // ─────────────────────────────────────────────────────────────────────────

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_engine == null || _animating) return;

            int n = _engine.State.BoardSize;

            // Zone de clic sur le bord gauche (canon J1)
            if (_engine.CurrentPlayer.PlayerNumber == 1 && e.X < _marginLeft - 5)
            {
                int row = (int)Math.Round((float)(Height - _marginBot - e.Y) / _cellSize);
                if (row >= 0 && row < n)
                {
                    _ = OnCanonMoved?.Invoke(row);
                    return;
                }
            }

            // Zone de clic sur le bord droit (canon J2)
            if (_engine.CurrentPlayer.PlayerNumber == 2 && e.X > Width - _marginRight + 5)
            {
                int row = (int)Math.Round((float)(Height - _marginBot - e.Y) / _cellSize);
                if (row >= 0 && row < n)
                {
                    _ = OnCanonMoved?.Invoke(row);
                    return;
                }
            }

            // Clic sur le plateau → placer un point
            int pcol = (int)Math.Round((float)(e.X - _marginLeft) / _cellSize);
            int prow = (int)Math.Round((float)(Height - _marginBot - e.Y) / _cellSize);

            if (prow >= 0 && prow < n && pcol >= 0 && pcol < n)
                OnIntersectionClicked?.Invoke(prow, pcol);
        }

        // Curseur pour indiquer les zones cliquables
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_engine == null) return;
            int n = _engine.State.BoardSize;
            bool onBorder = (e.X < _marginLeft - 5 && _engine.CurrentPlayer.PlayerNumber == 1) ||
                            (e.X > Width - _marginRight + 5 && _engine.CurrentPlayer.PlayerNumber == 2);
            Cursor = onBorder ? Cursors.Hand : Cursors.Default;
        }

        public void RefreshBoard()
        {
            RecalcSize();
            Invalidate();
        }
    }
}
