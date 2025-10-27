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
        if (fds[i].Delete(pathes))
        {
            fds.RemoveAt(i--);
        }
    }

    if (pathes.Count > 0)
    {
        InternelDriveInfo.RefreshDriveCache();
        FileUnlocker.UnlockModuleAndMemory(pathes.Select(pt => pt.FullPath).ToDictionary(s => s, s => 0));
        DeleteLockedFile(pathes,fds);
        if (pathes.Count > 0)
        {
            FileUnlocker.UnlockHandle(pathes.Select(pt => pt.FullPath).ToDictionary(s => s, s => 0));
            DeleteLockedFile(pathes,fds);
        }
        void DeleteLockedFile(List<FileNDir> pl,List<FileNDir> fds)
        {
            FileNDir fd1;
            for (int i = 0; i < pl.Count; i++)
            {
                fd1 = pl[i];
                if (fd1.Delete(null))
                {
                    pl.RemoveAt(i--);
                    for(int j = 0; j < fds.Count; j++)
                    {
                        if (fds[j].Equals(fd1)){
                            fds.RemoveAt(j);
                            break;
                        }
                    }
                }
            }
        }
    }
    ObjPool.ReturnFDList(pathes);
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
    Console.WriteLine($"正在删除{path}...");
    return path;
}
