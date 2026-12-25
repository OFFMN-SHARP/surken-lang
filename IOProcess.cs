using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;

namespace Surken
{
    public class IOProcess
    {
        public List<Exception> ErrorList=new List<Exception>();
        private Lock CatchLock=new Lock();
        private Lock CommitLock=new Lock();
        private Lock ErrorLock=new Lock();
        private System.Timers.Timer ProcessTimer = new System.Timers.Timer(100);
        private System.Timers.Timer ReadProcess=new System.Timers.Timer(100);
        private ConcurrentQueue<FileModel> FileModels = new ConcurrentQueue<FileModel>();
        private ConcurrentQueue<FileRename> Renames = new ConcurrentQueue<FileRename>();
        private ConcurrentQueue<string> ReadPaths = new ConcurrentQueue<string>();
        private List<MemoryMappedFile> CatchedBuffer=new List<MemoryMappedFile>();
        public Stream ControlStream = new MemoryStream();
        private struct FileRename
        {
            public string OriginPath;
            public string TempPath;
        }
        private class FileModel:IDisposable
        {
            public FileModel(string _path,bool cache=true)
            {
                if (File.Exists(Path.Combine(_path))){
                    ExName=Path.GetExtension(_path);
                    FileName=Path.GetFileNameWithoutExtension(_path);
                    PathName = Path.GetFullPath(_path);
                    ChangeHandle = new FileStream(
                        PathName, FileMode.Open, FileAccess.ReadWrite,
                         FileShare.ReadWrite | FileShare.Delete);
                    IsCached = cache;
                    if (cache)
                    {VirtualFileData = MemoryMappedFile.CreateFromFile(ChangeHandle, null, 0,MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, leaveOpen: true);}
                } else throw new FileNotFoundException();
            }
            public string PathName;
            public string FileName;
            public string ExName;
            public FileStream ChangeHandle;
            public bool IsCached = true;
            public bool IsInstall= false;
            public Int128 BytePosition = 0;
            public MemoryMappedFile VirtualFileData=null;
            public void StreamMove(int _value)
                => ChangeHandle.Seek(_value, SeekOrigin.Current);
            public void StreamReset()
                => ChangeHandle.Seek(0, SeekOrigin.Begin);
            
            public void Dispose()
            {
                VirtualFileData?.Dispose();
                ChangeHandle.Dispose();
            }
        }
        private void PushError(Exception _exception)
        {
            lock (ErrorLock)
            {

            }
        }
        public int SetCatchBuffer(string _path)
        {
            lock (CatchLock)
            {
                if (File.Exists(_path))
                {
                    ReadPaths.Enqueue(Path.GetFullPath(_path));
                    return ReadPaths.Count - 1;
                }
                else throw new FileNotFoundException();
            }
        }
        public MemoryMappedFile GetCatchBuffer(int _index)
        { lock (CatchLock) { return CatchedBuffer[_index]; } }
        private async Task CatchFile()
        {
            await Task.Run(() =>
            {
                lock (CatchLock) {
                    foreach (var old in CatchedBuffer) old.Dispose();
                    CatchedBuffer.Clear();
                    while(ReadPaths.TryDequeue(out var path))
                    {
                        var _fs = new FileStream(File.OpenHandle(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete), FileAccess.ReadWrite);
                        var mmf = MemoryMappedFile.CreateFromFile(_fs, null, 0, MemoryMappedFileAccess.ReadWrite, HandleInheritability.None, leaveOpen: true);
                        CatchedBuffer.Add(mmf);
                    }
                }
            });
        }
        private async Task NameTempFile()
        {
            await Task.Run(() =>
            {
                ConcurrentQueue<FileModel> files = new ConcurrentQueue<FileModel>(FileModels);
                try
                {
                    while(files.TryDequeue(out var model))
                    {
                        var TempPath = Path.Combine(Path.GetDirectoryName(model.PathName), model.FileName + $"{{{Guid.NewGuid().ToString()}}}" + model.ExName);
                        File.Create(TempPath).Close();
                        if (File.Exists(TempPath)) Renames.Enqueue(new FileRename
                        {
                            OriginPath = model.PathName,
                            TempPath = TempPath
                        });
                        else throw new FileNotFoundException();
                    }
                }catch(Exception ex)
                {
                    PushError(ex);
                }
            });
        }
        private async Task UpTempFile()
        {
            await Task.Run(() =>
            {
                try
                {
                    while(Renames.TryDequeue(out var old))
                    {
                        
                    }
                }catch(Exception ex)
                {
                    PushError(ex);
                }
            });
        }
        private async Task CommitBufferedFile()
        {

        }
        public IOProcess()
        {
            
        }
    }
}
