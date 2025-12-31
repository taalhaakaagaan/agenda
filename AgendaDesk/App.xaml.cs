
using System;
using System.Linq;
using System.Windows;
using AgendaDesk.Models;
using AgendaDesk.Services;

namespace AgendaDesk;

public partial class App : Application
{
	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		// Notification özelliği kaldırıldı.
	}

	// Notification özelliği kaldırıldı.
}
