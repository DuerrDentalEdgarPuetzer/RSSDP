using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rssdp;

namespace TestRssdp
{
	[TestClass, System.Runtime.InteropServices.GuidAttribute("5D0B3C0E-6F0A-4C57-9A53-3C1E8E0B7B52")]
	public class UdpSocketTests
	{
		[TestMethod]
		public async Task Dispose_DoesNotCauseUnobservedTaskException_WhenReceiveIsPending()
		{
			var unobserved = new ConcurrentQueue<Exception>();
			void OnUnobserved(object sender, UnobservedTaskExceptionEventArgs e)
			{
				unobserved.Enqueue(e.Exception);
				e.SetObserved();
			}

			TaskScheduler.UnobservedTaskException += OnUnobserved;
			try
			{
				var socket = new SocketFactory("127.0.0.1").CreateUdpSocket(0);
				var pending = socket.ReceiveAsync();
				socket.Dispose();

				try
				{
					await pending;
				}
				catch (OperationCanceledException)
				{
					// Expected, the receive was cancelled by Dispose.
				}
				pending = null;

				// The aborted receive task is only reported when it is finalized.
				for (var i = 0; i < 3; i++)
				{
					await Task.Delay(100);
					GC.Collect();
					GC.WaitForPendingFinalizers();
				}
			}
			finally
			{
				TaskScheduler.UnobservedTaskException -= OnUnobserved;
			}

			Assert.IsEmpty(unobserved, "Disposing a socket with a pending receive must not leave unobserved task exceptions.");
		}
	}
}
