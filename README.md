![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-blue)
![C#](https://img.shields.io/badge/C%23-7.3-purple)
![WinForms](https://img.shields.io/badge/WinForms-UI-green)

A sophisticated backtesting and trading strategy analysis tool built with C# WinForms, featuring an elegant UI and powerful analytics capabilities.

## 🎯 Features

### Interactive Menu System
- **Stylish Menu Interface**: Modern menu with custom background and animated button interactions
- **Hover Effects**: Gold-highlighted buttons with smooth font zoom effects
- **Responsive Design**: Adaptive layout that scales with window size (1270x720)

### Welcome Screen
- **Animated Introduction**: Character-by-character text animation
- **Custom Welcome Message**: "Welcome it's Pierre Chartier, X2007. Head of trading Vol & Hybrids"
- **Elegant Navigation**: Beautiful arrow button with hover effects

### Strategy Analysis
The backtester supports multiple trading strategies:
- **MA Crossover**: Moving Average Crossover strategy
- **Pairs Trading**: Statistical arbitrage strategy
- **Custom Strategies**: Extensible architecture for adding new strategies

### Analytics Suite
Comprehensive performance metrics including:
- **Performance Analytics**: Returns, Sharpe ratio, drawdowns
- **Risk Metrics**: Volatility, VaR, maximum drawdown
- **Portfolio Management**: Position sizing and capital allocation

### Monte Carlo Validation
- Statistical validation of strategies
- Risk assessment through simulation
- Confidence intervals for performance metrics

## 🚀 Getting Started

### Prerequisites
- **Visual Studio 2022** or later
- **.NET Framework 4.8**
- **Windows OS** (WinForms application)

### Installation

1. **Clone the repository**
   ```bash
   git clone https://github.com/yessinemx/StratlabX-Game.git
   cd StratlabX/StratlabX
   ```

2. **Install required assets**
   
   Place the following images in the `bin/Debug` folder:
   - `MenuBackground.png` (or `menubackground.png`) - Main menu background
   - `Welcome.png` - Welcome screen image
   - `background.png` - Main interface background
   - `pierre_chartier.png` - Character image
   - `bulle_vide.png` - Speech bubble

3. **Build the solution**
   
   Using Visual Studio MSBuild:
   ```powershell
   & "C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe" StratlabX.sln /t:Build /p:Configuration=Debug
   ```

4. **Run the application**
   ```powershell
   .\bin\Debug\StratlabX.exe
   ```

## 📁 Project Structure

```
StratlabX/
├── Analytics/              # Performance and risk analytics
│   ├── Metrics.cs
│   ├── Performance.cs
│   └── Risk.cs
├── App/                    # Main App UI
│   ├── Form1.cs        
│   ├── CashInputForm.cs
│   └── ResultsForm.cs
├── Core/                   # Core backtesting engine
│   ├── Backtest.cs
│   ├── BacktestRunner.cs
│   ├── DataLoader.cs
│   ├── MonteCarloValidator.cs
│   ├── Optimizer.cs
│   ├── PairsBacktest.cs
│   └── Portfolio.cs
├── Dtabase/                # Database files
│   ├── Commo.xlsx 
│   ├── Stocks.xlsx
│   └── Indices.xlsx
├── Models/                 # Data models
│   ├── Order.cs
│   └── PriceBar.cs
├── Strategies/             # Trading strategies
│   ├── Strategy.cs         # Base strategy class
│   ├── MACrossover.cs
│   └── PairsTrading.cs            
├── Program.cs             # Application entry point
└── ProgramTester.cs       # Testing utilities
```

## 🎨 UI Design

### Menu Navigation
- **START**: Launch the welcome screen
- **ABOUT**: Display application information
- **QUIT**: Exit application

### Color Scheme
- **Primary**: Gold (#FFD700) for highlights and hover effects
- **Background**: Custom images with dark overlays
- **Text**: White (#FFFFFF) for high contrast and readability

### Animations
- **Text Animation**: Character-by-character typewriter effect (50ms intervals)
- **Button Hover**: Font size expansion and color transition
- **Arrow Navigation**: Size and color morphing on hover

## 💻 Development

### Building from Source

**Debug Build:**
```powershell
MSBuild.exe StratlabX.sln /t:Build /p:Configuration=Debug
```

**Release Build:**
```powershell
MSBuild.exe StratlabX.sln /t:Build /p:Configuration=Release
```

### Architecture

The application follows a modular architecture:
- **Presentation Layer**: WinForms UI (Form1.cs)
- **Business Logic**: Core backtesting engine and strategies
- **Data Layer**: Models and data loading utilities
- **Analytics Layer**: Performance metrics and risk calculations

### Extensibility

Add custom strategies by inheriting from the `Strategy` base class:

```csharp
public class MyCustomStrategy : Strategy
{
    public override void OnBar(PriceBar bar)
    {
        // Your strategy logic here
    }
}
```

## 📊 Usage Example

1. **Launch Application**: Start with the elegant menu screen
2. **Navigate**: Click START or the arrow button
3. **View Welcome**: Watch the animated welcome message
4. **Analyze Strategies**: Use the backtesting interface to test trading strategies
5. **Review Results**: Examine performance metrics and risk analytics

## 🛠️ Technologies Used

- **C# 7.3**: Modern C# features
- **.NET Framework 4.8**: Robust framework support
- **WinForms**: Rich desktop UI
- **System.Drawing**: Custom graphics and image handling
- **System.Windows.Forms.Timer**: Smooth animations

## 📝 Configuration

### Window Settings
- **Default Size**: 1280x720 pixels
- **Position**: Center screen
- **Border**: Fixed (non-resizable)

### Animation Settings
- **Text Speed**: 50ms per character
- **Hover Transition**: Instant with smooth font scaling

## 📄 License

This project is private. All rights reserved.

## 👤 Authors

- Issam Fradi
- Yassine Mannai

## 🙏 Acknowledgments

- Built with passion for quantitative finance
- Designed for professional traders and analysts
- Inspired by modern financial technology platforms

---
**Note**: 
Make sure all required image assets are placed in the `bin/Debug` directory before running the application. 
The app will display warnings if any images are missing.
