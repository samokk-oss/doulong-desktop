using System.Collections.Generic;

namespace Doulong;

// The composer is only locked while the current HTTP submission is unconfirmed.
// Each accepted request can wait in the background independently of that lock.
internal sealed class ChatSubmitGate
{
    private int _version,_owner;
    internal bool IsBusy=>_owner!=0;
    internal int TryStart()
    {
        if(IsBusy)return 0;
        if(++_version==0)++_version;
        return _owner=_version;
    }
    internal bool Release(int lease)
    {
        if(lease==0 || _owner!=lease)return false;
        _owner=0;return true;
    }
}

internal sealed class PendingThoughts
{
    private readonly HashSet<int> _inFlight=new();
    private int _version;
    internal bool Any=>_inFlight.Count!=0;
    internal int Start()
    {
        do{if(++_version==0)++_version;}while(!_inFlight.Add(_version));
        return _version;
    }
    internal bool FinishAndWasLast(int request)=>_inFlight.Remove(request) && _inFlight.Count==0;
}
