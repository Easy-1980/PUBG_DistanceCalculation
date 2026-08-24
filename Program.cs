namespace PUBG_DistanceCalculation
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            using var singleInstanceMutex = new Mutex(
                initiallyOwned: true,
                name: @"Local\PUBG_CalDist.SingleInstance",
                createdNew: out bool isFirstInstance);

            if (!isFirstInstance)
            {
                MessageBox.Show("PUBG测距工具已经在运行。", "PUBG测距工具",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            Application.Run(new PUBG_Dist());
        }
    }
}
