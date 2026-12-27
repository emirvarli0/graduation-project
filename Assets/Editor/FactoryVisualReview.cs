using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

public static class FactoryVisualReview
{
    public static void StartEntry()
    {
        var menu=Object.FindFirstObjectByType<FactoryChapterMenu>();
        if(menu==null)throw new InvalidOperationException("Play first.");
        typeof(FactoryChapterMenu).GetMethod("BeginEntry",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(menu,null);
    }

    public static string MoveToRoom(string id)
    {
        var map=Object.FindFirstObjectByType<FactoryInvestigationLevel>();
        if(map==null||map.ChapterMenu==null)throw new InvalidOperationException("Play first.");
        var room=map.rooms.First(r=>r.roomId==id);
        map.ChapterMenu.SkipForEditorPreview();
        map.ClosePanels();map.ApplyFloor(room.floor);
        var target=new Vector3(room.footprint.center.x,room.floor*FactoryInvestigationLevel.FloorHeight,room.footprint.center.y);
        if(!NavMesh.SamplePosition(target,out var hit,6,map.player.Agent.areaMask))throw new InvalidOperationException("No path in "+id);
        map.player.Agent.Warp(hit.position);map.player.Stop();
        return "Moved visual review to "+id+" at "+hit.position;
    }
}
