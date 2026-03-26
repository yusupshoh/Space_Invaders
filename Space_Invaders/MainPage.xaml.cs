using Plugin.Maui.Audio;

namespace Space_Invaders;

public partial class MainPage : ContentPage
{
    private readonly IAudioManager _audioManager; 
    private IAudioPlayer _backgroundPlayer; 
    private bool _isGameRunning = false; 
    private bool _isProcessRunning = false; 
    private List<Image> _bullets = new();
    private List<Image> _enemies = new();
    private Random _random = new(); 
    private int _scoreCount = 0;
    private TimeSpan _gameTime = TimeSpan.Zero; 
    private double _enemySpeedY = 2.0;
    private double _enemySpeedX = 2.5;
    private int _spawnRate = 1500;

    public MainPage()
    {
        InitializeComponent();
        _audioManager = AudioManager.Current;
        StartBackgroundMusic();
    }

    private void OnPlayClicked(object sender, EventArgs e)
    {
        PlayButton.IsVisible = false;
        DifficultyMenu.IsVisible = true;
    }

    private void OnDifficultyClicked(object sender, EventArgs e)
    {
        var button = (Button)sender;
        string difficulty = button.CommandParameter.ToString();

        switch (difficulty)
        {
            case "Easy":
                _enemySpeedY = 2.0; _enemySpeedX = 2.0; _spawnRate = 1800;
                break;
            case "Normal":
                _enemySpeedY = 4.0; _enemySpeedX = 4.0; _spawnRate = 1000;
                break;
            case "Hard":
                _enemySpeedY = 6.0; _enemySpeedX = 7.0; _spawnRate = 600;
                break;
        }

        StartOverlay.IsVisible = false;
        StartOverlay.InputTransparent = true;

        ResetGame();
        _isGameRunning = true;
        StartGameProcesses();
    }

    private void OnChangeDifficultyClicked(object sender, EventArgs e)
    {
        _isGameRunning = false;
        _isProcessRunning = false;
        ClearAllElements();
        MenuOverlay.IsVisible = false;
        StartOverlay.IsVisible = true;
        StartOverlay.InputTransparent = false;
        PlayButton.IsVisible = false;
        DifficultyMenu.IsVisible = true;
    }

    private void StartGameProcesses()
    {
        if (_isProcessRunning) return;
        _isProcessRunning = true;
        StartGameLoop();
        StartAutoShooting();
        StartEnemySpawner();
        StartTimeCounter();
    }

    private async void StartGameLoop()
    {
        while (_isGameRunning)
        {
            await Task.Delay(20); 
            CheckCollisions();
        }
        _isProcessRunning = false; 
    }

    private void CheckCollisions()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var enemiesCopy = _enemies.ToList();
            var bulletsCopy = _bullets.ToList();

            foreach (var enemy in enemiesCopy)
            {
                var enemyRect = GetRect(enemy);
                foreach (var bullet in bulletsCopy)
                {
                    if (enemyRect.IntersectsWith(GetRect(bullet)))
                    {
                        _scoreCount++;
                        ScoreLabel.Text = $"Score: {_scoreCount}";
                        RemoveItem(enemy, _enemies);
                        RemoveItem(bullet, _bullets);
                        break;
                    }
                }
                if (enemyRect.IntersectsWith(GetRect(PlayerRocket)))
                {
                    GameOver();
                }
            }
        });
    }

    private Rect GetRect(VisualElement element)
    {
        return new Rect(element.X + element.TranslationX,
                        element.Y + element.TranslationY,
                        element.Width, element.Height);
    }

   

    private async void StartAutoShooting()
    {
        while (_isGameRunning)
        {
            CreateBullet();
            await Task.Delay(300);
        }
    }

    private void CreateBullet()
    {
        var bullet = new Image { Source = "bullet.png", WidthRequest = 10, HeightRequest = 20 };
        double startX = PlayerRocket.X + PlayerRocket.TranslationX + (PlayerRocket.Width / 2) - 5;
        double startY = PlayerRocket.Y + PlayerRocket.TranslationY;
        AbsoluteLayout.SetLayoutBounds(bullet, new Rect(startX, startY, 10, 20));
        GameCanvas.Children.Add(bullet);
        _bullets.Add(bullet);
        bullet.TranslateTo(0, -1200, 1000).ContinueWith(t => RemoveItem(bullet, _bullets));
    }

    private async void StartEnemySpawner()
    {
        while (_isGameRunning)
        {
            CreateEnemy();
            await Task.Delay(_random.Next(_spawnRate, _spawnRate + 500));
        }
    }

    private void CreateEnemy()
    {
        double screenWidth = DeviceDisplay.MainDisplayInfo.Width / DeviceDisplay.MainDisplayInfo.Density;
        var enemy = new Image
        {
            Source = $"enemy{_random.Next(1, 9)}.png",
            WidthRequest = 50,
            HeightRequest = 50,
            ClassId = _random.Next(0, 2) == 0 ? "L" : "R" 
        };

        double randomX = _random.Next(20, (int)screenWidth - 70);
        AbsoluteLayout.SetLayoutBounds(enemy, new Rect(randomX, -60, 50, 50));

        GameCanvas.Children.Add(enemy);
        _enemies.Add(enemy);

        AnimateEnemy(enemy, screenWidth);
    }

    private async void AnimateEnemy(Image enemy, double screenWidth)
    {
        string dir = enemy.ClassId;
        while (_isGameRunning && _enemies.Contains(enemy))
        {
            double curX = enemy.X + enemy.TranslationX;

            if (dir == "R" && curX + 50 >= screenWidth) dir = "L";
            else if (dir == "L" && curX <= 0) dir = "R";

            enemy.TranslationX += (dir == "R" ? _enemySpeedX : -_enemySpeedX);
            enemy.TranslationY += _enemySpeedY;

            if (enemy.Y + enemy.TranslationY > 1000) { RemoveItem(enemy, _enemies); break; }
            await Task.Delay(16);
        }
    }

    private async void OnLeftButtonClicked(object sender, EventArgs e) => await MoveRocket(-40);
    private async void OnRightButtonClicked(object sender, EventArgs e) => await MoveRocket(40);

    private async Task MoveRocket(double step)
    {
        if (!_isGameRunning) return;
        double screenWidth = DeviceDisplay.MainDisplayInfo.Width / DeviceDisplay.MainDisplayInfo.Density;
        double newX = PlayerRocket.TranslationX + step;
        double limit = (screenWidth / 2) - (PlayerRocket.Width / 2);
        if (newX < -limit) newX = -limit;
        if (newX > limit) newX = limit;

        await PlayerRocket.TranslateTo(newX, 0, 80, Easing.Linear);
    }


    private void GameOver()
    {
        _isGameRunning = false;
        MenuTitleLabel.Text = "O'YIN TUGADI";
        ScoreLabel.Text = $"Natija: {_scoreCount}";
        TimeLabel.Text = $"Vaqt: {_gameTime:mm\\:ss}";
        MenuOverlay.IsVisible = true;
        ResumeButton.IsVisible = false;
    }

    private void OnPauseClicked(object sender, EventArgs e)
    {
        if (!_isGameRunning) return;
        _isGameRunning = false;
        MenuTitleLabel.Text = "PAUZA";
        MenuOverlay.IsVisible = true;
        ResumeButton.IsVisible = true;
    }

    private void OnResumeClicked(object sender, EventArgs e)
    {
        MenuOverlay.IsVisible = false;
        _isGameRunning = true;
        StartGameProcesses();
        ClearAllElements();
    }

    private void OnRestartClicked(object sender, EventArgs e)
    {
        MenuOverlay.IsVisible = false;
        ResetGame();
        _isGameRunning = true;
        StartGameProcesses();
    }

    private void ResetGame()
    {
        _scoreCount = 0;
        _gameTime = TimeSpan.Zero;
        ScoreLabel.Text = "Score: 0";
        PlayerRocket.TranslationX = 0;
        ClearAllElements();
    }

    private void RemoveItem(Image img, List<Image> list)
    {
        MainThread.BeginInvokeOnMainThread(() => {
            if (list.Contains(img)) list.Remove(img);
            if (GameCanvas.Children.Contains(img)) GameCanvas.Children.Remove(img);
        });
    }

    private void ClearAllElements()
    {
        foreach (var e in _enemies.ToList()) RemoveItem(e, _enemies);
        foreach (var b in _bullets.ToList()) RemoveItem(b, _bullets);
    }

    private async void StartTimeCounter()
    {
        while (_isGameRunning)
        {
            await Task.Delay(1000);
            if (_isGameRunning) _gameTime = _gameTime.Add(TimeSpan.FromSeconds(1));
        }
    }

    private async void StartBackgroundMusic()
    {
        try
        {
            var stream = await FileSystem.OpenAppPackageFileAsync("background_music.wav");
            _backgroundPlayer = _audioManager.CreatePlayer(stream);
            _backgroundPlayer.Loop = true;
            _backgroundPlayer.Play();
        }
        catch { }
    }
}