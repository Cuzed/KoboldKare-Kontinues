using Photon.Pun;

// Echo: when it cums, its partners cum too. Each partner's owner triggers its orgasm (if it has energy). Partners
// still recovering (stimulation below 0) don't, so two Echo kobolds don't set each other off forever.
public class EchoKeyword : KeywordBase {
    public override KoboldKeyword Id => KoboldKeyword.Echo;
    public override string Name => "Echo";
    public override string Description => "partners cum along";
    public override string Color => "#B39DFF";

    public override void OnOrgasm() {
        // Partners() is a new list: the partner's Cum (an RPC that runs right away here) asks for partners too.
        foreach (Kobold partner in Partners()) {
            if (partner.photonView.IsMine && partner.stimulation >= 0f && partner.TryConsumeEnergy(1)) {
                partner.photonView.RPC(nameof(Kobold.Cum), RpcTarget.All);
            }
        }
    }
}
