// 
// 	WpfControlThreadingExtensions.cs
// 	AuroraAssetEditor
// 
// 	Created by Swizzy on 14/05/2015
// 	Copyright (c) 2015 Swizzy. All rights reserved.
// 	Traducción al español por JRS11InGame

namespace AuroraAssetEditor.Classes {
    using System;
    using System.Threading;
    using System.Windows.Threading;

    public static class WpfControlThreadingExtensions
    {

        public static void InvokeIfRequired(this Dispatcher disp, Action dotIt, DispatcherPriority priority)
        {
            if (disp.Thread != Thread.CurrentThread)
                disp.Invoke(priority, dotIt);
            else
                dotIt();
        }
    }
}