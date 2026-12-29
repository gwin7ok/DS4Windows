/*
DS4Windows
Copyright (C) 2023  Travis Nickles

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 3 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using System.Windows;
using System.Windows.Input;
using DS4Windows.UI.ViewModels;
using DS4Windows.UI.ViewModels.Util;

namespace DS4Windows.UI
{
    /// <summary>
    /// Interaction logic for About.xaml
    /// </summary>
    public partial class About : Window
    {
        public ICommand CloseWindowCommand { get; }

        // 開くリンクとバージョンは ViewModel が持つ（View は OS の呼び出しもサービスも参照しない）。
        public About(AboutViewModel viewModel)
        {
            if (viewModel == null) throw new System.ArgumentNullException(nameof(viewModel));

            CloseWindowCommand = CommandGuard.CreateSync(Close, name: nameof(CloseWindowCommand));
            InitializeComponent();
            DataContext = viewModel;

            headerLb.Content += $"{viewModel.ApplicationVersion})";
        }
    }
}
