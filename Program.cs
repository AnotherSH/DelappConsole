using DelApp.Internals;
using System.Text;
using System.Text.RegularExpressions;

NormalDel(args);
static void NormalDel(string[] args)
{
    if(args == null || args.Length == 0)
    {
        Console.WriteLine("需要文件路径参数！");
        return;
    }
    List<FileNDir> fds = (from p in args select  new FileNDir(CheckPath(p))).ToList();
    List<FileNDir> pathes = ObjPool.RentFDList();
    for (int i=0;i<fds.Count;i++)
    {
        fds[i].Delete(pathes);
    }

    if (fds.Count > 0)
    {
        InternelDriveInfo.RefreshDriveCache();
        FileUnlocker.UnlockModuleAndMemory(fds.Select(pt => pt.FullPath).ToDictionary(s => s, s => 0));
        DeleteLockedFile(fds);
        if (fds.Count > 0)
        {
            FileUnlocker.UnlockHandle(fds.Select(pt => pt.FullPath).ToDictionary(s => s, s => 0));
            DeleteLockedFile(fds);
        }
        void DeleteLockedFile(List<FileNDir> pl)
        {
            FileNDir fd1;
            for (int i = 0; i < pl.Count; i++)
            {
                fd1 = pl[i];
                if (fd1.Delete(null))
                {
                    pl.RemoveAt(i--);
                }
            }
        }
    }
    ObjPool.ReturnFDList(fds);
    Console.WriteLine("删除操作完成！");
}

static string CheckPath(string path)
{
    if (path.Contains(":"))
    {
        return path;
    }
    char[] symbol = ['$', '^','(',')','.'];
    string[] files = Directory.GetFiles(Environment.CurrentDirectory);
    string[] dirs= Directory.GetDirectories(Environment.CurrentDirectory);
    Match nameMatch = Regex.Match(path,"\\.?\\\\?([^<>:\"\\/\\\\|*?\\.]+)(\\.[0-9A-Za-z]+)?$");
    if (nameMatch.Success)
    {
        string nameMatchFixed = nameMatch.Groups[1].Value;
        foreach(char s in symbol)
        {
            int index = nameMatchFixed.IndexOf(s);
            if (index>=0)
            {
                nameMatchFixed=nameMatchFixed.Insert(index,"\\");
            }
        }

        var result = (from f in files where Regex.IsMatch(f, $"\\\\{nameMatchFixed}\\.[0-9A-Za-z]+$") select f);

        if (result.Count() == 0)
        {
            result = (from d in dirs where Regex.IsMatch(d, $"\\\\{nameMatchFixed}[\\\\\\/]?$") select d);
            if (result.Count() == 0)
            {
                return path;
            }
        }
        return result.First<string>();
    }
    return path;
}
