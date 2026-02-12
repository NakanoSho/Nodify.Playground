using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace Nodify.Playground
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            // 設定クラスの初期化を強制（シングルトンの初期化タイミングを早める）
            var playgroundSettings = PlaygroundSettings.Instance;
            var editorSettings = EditorSettings.Instance;
        }
    }
}
