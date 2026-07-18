using System;
using System.Text;
using System.Threading;

namespace Tetris
{
    public class Tetromino
    {
        public int[,] Shape;
        public int X;
        public int Y;
        public ConsoleColor Color;

        private static readonly int[][,] Shapes = new int[][,]
        {
            new int[,] { {0,0,0,0}, {1,1,1,1}, {0,0,0,0}, {0,0,0,0} },
            new int[,] { {0,1,1,0}, {0,1,1,0}, {0,0,0,0}, {0,0,0,0} },
            new int[,] { {0,0,0,0}, {0,1,1,1}, {0,0,1,0}, {0,0,0,0} },
            new int[,] { {0,0,0,0}, {0,0,1,1}, {0,1,1,0}, {0,0,0,0} },
            new int[,] { {0,0,0,0}, {0,1,1,0}, {0,0,1,1}, {0,0,0,0} },
            new int[,] { {0,0,0,0}, {0,1,0,0}, {0,1,1,1}, {0,0,0,0} },
            new int[,] { {0,0,0,0}, {0,0,0,1}, {0,1,1,1}, {0,0,0,0} }
        };

        private static readonly ConsoleColor[] Colors = new ConsoleColor[]
        {
            ConsoleColor.Cyan, ConsoleColor.Yellow, ConsoleColor.Magenta,
            ConsoleColor.Green, ConsoleColor.Red, ConsoleColor.Blue, ConsoleColor.DarkYellow
        };

        private static readonly Random rnd = new Random();

        public static Tetromino CreateRandom(int startX, int startY)
        {
            int index = rnd.Next(Shapes.Length);
            Tetromino t = new Tetromino();
            t.Shape = (int[,])Shapes[index].Clone();
            t.Color = Colors[index];
            t.X = startX;
            t.Y = startY;
            return t;
        }

        public int[,] GetRotated()
        {
            int size = Shape.GetLength(0);
            int[,] rotated = new int[size, size];

            for (int row = 0; row < size; row++)
                for (int col = 0; col < size; col++)
                    rotated[col, size - 1 - row] = Shape[row, col];

            return rotated;
        }
    }

    public class Board
    {
        public int Width { get; }
        public int Height { get; }
        public int[,] Grid;

        public Board(int width, int height)
        {
            Width = width;
            Height = height;
            Grid = new int[height, width];
        }

        public bool CanPlace(int[,] shape, int x, int y)
        {
            int size = shape.GetLength(0);

            for (int row = 0; row < size; row++)
            {
                for (int col = 0; col < size; col++)
                {
                    if (shape[row, col] == 0) continue;

                    int boardX = x + col;
                    int boardY = y + row;

                    if (boardX < 0 || boardX >= Width || boardY >= Height)
                        return false;

                    if (boardY >= 0 && Grid[boardY, boardX] == 1)
                        return false;
                }
            }
            return true;
        }

        public void Place(Tetromino t)
        {
            int size = t.Shape.GetLength(0);

            for (int row = 0; row < size; row++)
            {
                for (int col = 0; col < size; col++)
                {
                    if (t.Shape[row, col] == 1)
                    {
                        int boardX = t.X + col;
                        int boardY = t.Y + row;

                        if (boardY >= 0 && boardY < Height && boardX >= 0 && boardX < Width)
                        {
                            Grid[boardY, boardX] = 1;
                        }
                    }
                }
            }
        }

        public int ClearFullLines()
        {
            int linesCleared = 0;

            for (int row = Height - 1; row >= 0; row--)
            {
                bool full = true;
                for (int col = 0; col < Width; col++)
                {
                    if (Grid[row, col] == 0) { full = false; break; }
                }

                if (full)
                {
                    linesCleared++;

                    for (int r = row; r > 0; r--)
                        for (int col = 0; col < Width; col++)
                            Grid[r, col] = Grid[r - 1, col];

                    for (int col = 0; col < Width; col++)
                        Grid[0, col] = 0;

                    row++;
                }
            }
            return linesCleared;
        }

        public void Draw(Tetromino current, int score)
        {
            SafeSetCursorHome();

            StringBuilder sb = new StringBuilder();
            int[,] display = (int[,])Grid.Clone();

            if (current != null)
            {
                int size = current.Shape.GetLength(0);
                for (int row = 0; row < size; row++)
                {
                    for (int col = 0; col < size; col++)
                    {
                        if (current.Shape[row, col] == 1)
                        {
                            int boardX = current.X + col;
                            int boardY = current.Y + row;
                            if (boardY >= 0 && boardY < Height && boardX >= 0 && boardX < Width)
                                display[boardY, boardX] = 1;
                        }
                    }
                }
            }

            sb.Append("Очки: ").Append(score).Append("        \n");
            sb.Append(new string('=', Width + 2)).Append("\n");

            for (int row = 0; row < Height; row++)
            {
                sb.Append('|');
                for (int col = 0; col < Width; col++)
                    sb.Append(display[row, col] == 1 ? '#' : ' ');
                sb.Append('|');
                sb.Append("\n");
            }

            sb.Append(new string('=', Width + 2)).Append("\n");
            sb.Append("Стрелки: движение | Вверх: поворот | Esc: выход   \n");

            Console.Write(sb.ToString());
        }

        // Безопасная установка курсора в начало - если консоль не поддерживает, просто игнорируем
        private static void SafeSetCursorHome()
        {
            try
            {
                Console.SetCursorPosition(0, 0);
            }
            catch
            {
                // консоль не поддерживает позиционирование курсора - ничего страшного
            }
        }
    }

    class Program
    {
        static void Main()
        {
            SafeHideCursor();
            SafeClear();
            PlayGame();
        }

        static void PlayGame()
        {
            const int width = 10;
            const int height = 20;

            Board board = new Board(width, height);
            int score = 0;
            bool gameOver = false;

            Tetromino current = Tetromino.CreateRandom(width / 2 - 2, 0);

            DateTime lastTick = DateTime.Now;
            int fallDelayMs = 500;

            while (!gameOver)
            {
                if (Console.KeyAvailable)
                {
                    ConsoleKey key = Console.ReadKey(true).Key;

                    if (key == ConsoleKey.Escape)
                    {
                        return;
                    }
                    else if (key == ConsoleKey.LeftArrow)
                    {
                        if (board.CanPlace(current.Shape, current.X - 1, current.Y))
                            current.X -= 1;
                    }
                    else if (key == ConsoleKey.RightArrow)
                    {
                        if (board.CanPlace(current.Shape, current.X + 1, current.Y))
                            current.X += 1;
                    }
                    else if (key == ConsoleKey.DownArrow)
                    {
                        if (board.CanPlace(current.Shape, current.X, current.Y + 1))
                            current.Y += 1;
                    }
                    else if (key == ConsoleKey.UpArrow)
                    {
                        int[,] rotated = current.GetRotated();
                        if (board.CanPlace(rotated, current.X, current.Y))
                            current.Shape = rotated;
                    }
                }

                if ((DateTime.Now - lastTick).TotalMilliseconds >= fallDelayMs)
                {
                    lastTick = DateTime.Now;

                    if (board.CanPlace(current.Shape, current.X, current.Y + 1))
                    {
                        current.Y += 1;
                    }
                    else
                    {
                        board.Place(current);

                        int cleared = board.ClearFullLines();
                        score += cleared * 100;

                        current = Tetromino.CreateRandom(width / 2 - 2, 0);

                        if (!board.CanPlace(current.Shape, current.X, current.Y))
                        {
                            gameOver = true;
                        }
                    }
                }

                board.Draw(current, score);
                Thread.Sleep(30);
            }

            SafeClear();
            Console.WriteLine("ИГРА ОКОНЧЕНА!");
            Console.WriteLine("Ваш счёт: " + score);
            Console.WriteLine();
            Console.WriteLine("Начать заново? (Y - да, любая другая клавиша - выход)");

            ConsoleKey answer = Console.ReadKey(true).Key;
            if (answer == ConsoleKey.Y)
            {
                SafeClear();
                PlayGame();
            }
        }

        private static void SafeHideCursor()
        {
            try
            {
                Console.CursorVisible = false;
            }
            catch
            {
                // не поддерживается - пропускаем
            }
        }

        private static void SafeClear()
        {
            try
            {
                Console.Clear();
            }
            catch
            {
                // не поддерживается - пропускаем
            }
        }
    }
}