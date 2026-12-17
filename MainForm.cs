using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Gomoku;

internal sealed class MainForm : Form
{
    private const int BoardSize = 16;
    private const int CellSize = 38;
    private const int BoardMargin = 32;
    private const int StoneRadius = 16;
    private const int Empty = 0;
    private const int Black = 1;
    private const int White = 2;

    private static readonly (int Row, int Col)[] Directions =
    {
        (0, 1),
        (1, 0),
        (1, 1),
        (1, -1),
    };

    private readonly int[,] _board = new int[BoardSize, BoardSize];
    private readonly List<(int Row, int Col)> _moves = new();
    private int _currentPlayer = Black;
    private bool _gameOver;
    private bool _vsComputer = true;

    private readonly Label _statusLabel;
    private readonly Button _newGameButton;
    private readonly ComboBox _modeComboBox;

    public MainForm()
    {
        Text = "五子棋 Gomoku";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        DoubleBuffered = true;

        int boardPixels = BoardMargin * 2 + CellSize * (BoardSize - 1);
        ClientSize = new Size(boardPixels + 180, boardPixels + 40);

        _statusLabel = new Label
        {
            Location = new Point(boardPixels + 12, 16),
            Size = new Size(160, 60),
            Font = new Font("Microsoft YaHei", 11F, FontStyle.Bold),
        };

        _newGameButton = new Button
        {
            Location = new Point(boardPixels + 12, 90),
            Size = new Size(160, 34),
            Text = "新游戏",
            Font = new Font("Microsoft YaHei", 10F),
        };
        _newGameButton.Click += NewGameButton_Click;

        _modeComboBox = new ComboBox
        {
            Location = new Point(boardPixels + 12, 140),
            Size = new Size(160, 28),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Microsoft YaHei", 10F),
        };
        _modeComboBox.Items.Add("人机对战（你执黑）");
        _modeComboBox.Items.Add("双人对战");
        _modeComboBox.SelectedIndex = 0;
        _modeComboBox.SelectedIndexChanged += ModeComboBox_SelectedIndexChanged;

        var hintLabel = new Label
        {
            Location = new Point(boardPixels + 12, 182),
            Size = new Size(160, 120),
            Font = new Font("Microsoft YaHei", 9F),
            Text = "黑棋 X 先手\n\n鼠标左键落子\n\n五子连珠即获胜\n\n输入 q 不可用；本窗口直接操作",
        };

        Controls.Add(_statusLabel);
        Controls.Add(_newGameButton);
        Controls.Add(_modeComboBox);
        Controls.Add(hintLabel);

        Paint += MainForm_Paint;
        MouseClick += MainForm_MouseClick;

        NewGame();
    }

    private void NewGame()
    {
        Array.Clear(_board, 0, _board.Length);
        _moves.Clear();
        _currentPlayer = Black;
        _gameOver = false;
        UpdateStatus("轮到黑棋 X");
        Invalidate();
    }

    private void NewGameButton_Click(object? sender, EventArgs e)
    {
        NewGame();
    }

    private void ModeComboBox_SelectedIndexChanged(object? sender, EventArgs e)
    {
        _vsComputer = _modeComboBox.SelectedIndex == 0;
        NewGame();
    }

    private void MainForm_MouseClick(object? sender, MouseEventArgs e)
    {
        if (_gameOver || e.Button != MouseButtons.Left)
        {
            return;
        }

        (int row, int col) = GetCellAt(e.Location);
        if (row < 0 || row >= BoardSize || col < 0 || col >= BoardSize)
        {
            return;
        }

        if (_vsComputer && _currentPlayer != Black)
        {
            return;
        }

        PlaceStone(row, col, _currentPlayer);
    }

    private void PlaceStone(int row, int col, int player)
    {
        if (_board[row, col] != Empty)
        {
            return;
        }

        _board[row, col] = player;
        _moves.Add((row, col));

        if (HasFiveInARow(row, col, player))
        {
            _gameOver = true;
            UpdateStatus(player == Black
                ? (_vsComputer ? "你赢了！黑棋五子连珠" : "黑棋 X 获胜！")
                : (_vsComputer ? "电脑获胜！白棋五子连珠" : "白棋 O 获胜！"));
            Invalidate();
            return;
        }

        if (_moves.Count == BoardSize * BoardSize)
        {
            _gameOver = true;
            UpdateStatus("平局：棋盘已满");
            Invalidate();
            return;
        }

        _currentPlayer = player == Black ? White : Black;
        UpdateStatus(_currentPlayer == Black ? "轮到黑棋 X" : "轮到白棋 O");
        Invalidate();

        if (_vsComputer && _currentPlayer == White && !_gameOver)
        {
            (int computerRow, int computerCol) = ChooseComputerMove();
            PlaceStone(computerRow, computerCol, White);
        }
    }

    private (int Row, int Col) GetCellAt(Point point)
    {
        int row = (int)Math.Round((point.Y - BoardMargin) / (double)CellSize);
        int col = (int)Math.Round((point.X - BoardMargin) / (double)CellSize);
        return (row, col);
    }

    private void UpdateStatus(string text)
    {
        _statusLabel.Text = text;
    }

    private void MainForm_Paint(object? sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(245, 225, 179));

        using var gridPen = new Pen(Color.FromArgb(80, 55, 35), 1.5F);
        for (int i = 0; i < BoardSize; i++)
        {
            int x = BoardMargin + i * CellSize;
            int y = BoardMargin + i * CellSize;
            g.DrawLine(gridPen, BoardMargin, y, BoardMargin + (BoardSize - 1) * CellSize, y);
            g.DrawLine(gridPen, x, BoardMargin, x, BoardMargin + (BoardSize - 1) * CellSize);
        }

        int starRadius = 4;
        foreach ((int row, int col) in new[] { (3, 3), (3, 12), (7, 7), (12, 3), (12, 12) })
        {
            int x = BoardMargin + col * CellSize;
            int y = BoardMargin + row * CellSize;
            g.FillEllipse(Brushes.SaddleBrown, x - starRadius, y - starRadius, starRadius * 2, starRadius * 2);
        }

        for (int row = 0; row < BoardSize; row++)
        {
            for (int col = 0; col < BoardSize; col++)
            {
                if (_board[row, col] == Empty)
                {
                    continue;
                }

                int x = BoardMargin + col * CellSize;
                int y = BoardMargin + row * CellSize;
                DrawStone(g, x, y, _board[row, col]);
            }
        }
    }

    private static void DrawStone(Graphics g, int centerX, int centerY, int player)
    {
        var rect = new Rectangle(centerX - StoneRadius, centerY - StoneRadius, StoneRadius * 2, StoneRadius * 2);
        if (player == Black)
        {
            using var brush = new SolidBrush(Color.FromArgb(30, 30, 30));
            g.FillEllipse(brush, rect);
        }
        else
        {
            using var brush = new SolidBrush(Color.White);
            g.FillEllipse(brush, rect);
            using var pen = new Pen(Color.Gray, 1F);
            g.DrawEllipse(pen, rect);
        }
    }

    private bool HasFiveInARow(int row, int col, int player)
    {
        foreach ((int dr, int dc) in Directions)
        {
            int count = 1;
            count += CountDirection(row, col, dr, dc, player);
            count += CountDirection(row, col, -dr, -dc, player);
            if (count >= 5)
            {
                return true;
            }
        }

        return false;
    }

    private int CountDirection(int row, int col, int dr, int dc, int player)
    {
        int count = 0;
        int r = row + dr;
        int c = col + dc;

        while (r >= 0 && r < BoardSize && c >= 0 && c < BoardSize && _board[r, c] == player)
        {
            count++;
            r += dr;
            c += dc;
        }

        return count;
    }

    private (int Row, int Col) ChooseComputerMove()
    {
        var emptyCells = new List<(int Row, int Col, int Score)>();
        var random = new Random();

        for (int row = 0; row < BoardSize; row++)
        {
            for (int col = 0; col < BoardSize; col++)
            {
                if (_board[row, col] != Empty)
                {
                    continue;
                }

                _board[row, col] = White;
                bool computerWins = HasFiveInARow(row, col, White);
                _board[row, col] = Empty;
                if (computerWins)
                {
                    return (row, col);
                }

                _board[row, col] = Black;
                bool humanWins = HasFiveInARow(row, col, Black);
                _board[row, col] = Empty;
                if (humanWins)
                {
                    return (row, col);
                }

                int score = ScoreCell(row, col);
                emptyCells.Add((row, col, score));
            }
        }

        int bestScore = emptyCells.Max(cell => cell.Score);
        var bestCells = emptyCells.Where(cell => cell.Score == bestScore).ToList();
        var chosen = bestCells[random.Next(bestCells.Count)];
        return (chosen.Row, chosen.Col);
    }

    private int ScoreCell(int row, int col)
    {
        int score = 0;
        foreach ((int dr, int dc) in Directions)
        {
            score += ScoreDirection(row, col, dr, dc, White);
            score += ScoreDirection(row, col, -dr, -dc, White);
            score += ScoreDirection(row, col, dr, dc, Black);
            score += ScoreDirection(row, col, -dr, -dc, Black);
        }

        int center = BoardSize / 2;
        score += Math.Max(0, 4 - Math.Abs(row - center) - Math.Abs(col - center));
        return score;
    }

    private int ScoreDirection(int row, int col, int dr, int dc, int player)
    {
        int consecutive = 0;
        int openEnds = 0;
        int r = row + dr;
        int c = col + dc;

        while (r >= 0 && r < BoardSize && c >= 0 && c < BoardSize && _board[r, c] == player)
        {
            consecutive++;
            r += dr;
            c += dc;
        }

        if (r >= 0 && r < BoardSize && c >= 0 && c < BoardSize && _board[r, c] == Empty)
        {
            openEnds++;
        }

        if (consecutive == 0)
        {
            return 0;
        }

        int baseScore = consecutive switch
        {
            1 => 1,
            2 => 10,
            3 => 100,
            4 => 1000,
            _ => 10000,
        };

        return baseScore * (openEnds == 0 ? 0 : openEnds);
    }
}
