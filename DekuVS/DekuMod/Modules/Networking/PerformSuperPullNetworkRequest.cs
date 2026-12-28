using DekuMod.SkillStates;
using R2API.Networking.Interfaces;
using RoR2;
using UnityEngine;
using UnityEngine.Networking;

namespace DekuMod.Modules.Networking
{
    //asks the server to drag enemies together, so it also works when Deku isn't the host
    internal class PerformSuperPullNetworkRequest : INetMessage
    {
        NetworkInstanceId dekuNetID;
        bool isTornado;
        Vector3 holdPoint;
        Vector3 slamPoint;
        float damage;
        bool crit;

        public PerformSuperPullNetworkRequest()
        {
        }

        public PerformSuperPullNetworkRequest(NetworkInstanceId dekuNetID, bool isTornado, Vector3 holdPoint, Vector3 slamPoint, float damage, bool crit)
        {
            this.dekuNetID = dekuNetID;
            this.isTornado = isTornado;
            this.holdPoint = holdPoint;
            this.slamPoint = slamPoint;
            this.damage = damage;
            this.crit = crit;
        }

        public void Serialize(NetworkWriter writer)
        {
            writer.Write(dekuNetID);
            writer.Write(isTornado);
            writer.Write(holdPoint);
            writer.Write(slamPoint);
            writer.Write(damage);
            writer.Write(crit);
        }

        public void Deserialize(NetworkReader reader)
        {
            dekuNetID = reader.ReadNetworkId();
            isTornado = reader.ReadBoolean();
            holdPoint = reader.ReadVector3();
            slamPoint = reader.ReadVector3();
            damage = reader.ReadSingle();
            crit = reader.ReadBoolean();
        }

        public void OnReceived()
        {
            if (!NetworkServer.active) return;

            GameObject masterObject = Util.FindNetworkObject(dekuNetID);
            CharacterMaster master = masterObject ? masterObject.GetComponent<CharacterMaster>() : null;
            CharacterBody dekuBody = master ? master.GetBody() : null;
            if (!dekuBody) return;

            SuperPullComponent pull = new GameObject("DekuSuperPull").AddComponent<SuperPullComponent>();
            pull.dekuBody = dekuBody;
            pull.isTornado = isTornado;
            pull.holdPoint = holdPoint;
            pull.slamPoint = slamPoint;
            pull.damage = damage;
            pull.crit = crit;
        }
    }
}
