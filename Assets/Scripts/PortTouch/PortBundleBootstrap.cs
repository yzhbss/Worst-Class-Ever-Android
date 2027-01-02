using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Android 资源包引导（修复原 Windows 版资源包在 Android 无法加载的问题）。
///
/// 游戏场景/资源全部通过 libx(XAsset) 从 StreamingAssets 里的 AssetBundle(*.unity3d) 加载。
/// 但在 Android 上 StreamingAssets 位于 APK 内（jar:file://...!/assets），
/// libx 的 AssetBundle.LoadFromFile 不能直接从 APK 读取；
/// 所以首次启动时把资源包从 APK 流式解压到 persistentDataPath，再让 libx 按普通目录加载。
/// （CI 构建时 Unity 会按 Android 目标重新生成全部资源包，见 AndroidBuilder.RebuildAndroidBundles）
/// </summary>
public class PortBundleBootstrap : MonoBehaviour
{
    private const string BundleVersion = "v150-android-4";
    private const int Workers = 4;

    // APK 内全部资源包名（783 个，含独立配置包 portsettings.unity3d）。构建时由 AndroidBuilder 校验必须与本次构建的 StreamingAssets 完全一致，
    // 名单过期会漏解压新资源包（例如 1.5.1 新增的 02fe*d51ab 校园大门包）→ 场景依赖缺失而蓝屏。
    private const string NameList =
        "0039007dcd17d6d80b1ed145999548d1.unity3d 005acca43d3da401ecf5b0883ae8728f.unity3d 007b41c5b1ffd9f4db30d36fa44bfd24.unity3d 009bf0fd1cf3b3a526a2d7705266a779.unity3d 00bfd8183fcedbbf3c7944f2f5fd2175.unity3d 01840d500d464e6700050a92f116fec5.unity3d " +
        "01977a193ba00fa9c590b0749e3d39aa.unity3d 01e31c61ffd7cedec2ddea7f76ca9a57.unity3d 02d4f1b7dc87007259e8c32ffff77c7e.unity3d 02fe2d51ab261fe900d63067ce169618.unity3d 0427bdfd20dacef8da944eaa28bdd8e0.unity3d 04690eff1bfcdce385691b02db519353.unity3d " +
        "04beedbd28654cc42194b49fe3a1ed5c.unity3d 04dbeda4a72d9ac0f691a6d94fb9aa90.unity3d 054fac0b587877a62e9ac945159831fe.unity3d 057d90abf2b39edf491808994656cab2.unity3d 05f10ecef192c724ac3332bfbf004b7f.unity3d 05f242f97313e30499a0613a9dc9116c.unity3d " +
        "06156212d82924bcb46d176c4acbf053.unity3d 0634c0c5a2b2bb6db3e7b6442dc3b1b9.unity3d 074fcf26b956ae2f1c96f4dbde753989.unity3d 08ac26a3e0ff6898bd43a36e5bbb09da.unity3d 08e33e72518cbaf7f22a0ee8dddd57d9.unity3d 08f470554665e870c0f59d0e744f9775.unity3d " +
        "09097c2f119508fc5e365cbfc0bb7f0c.unity3d 0938b5a262c5d536ec20acd6e262d6f7.unity3d 09a8211ae84a52b15bca4e1e11708b3b.unity3d 09d5345552f6c4a537bc6a198cc50a61.unity3d 09df546b749c3d5704e676e5b2b9a22f.unity3d 0b07263f4408875630ba3d80b3a79146.unity3d " +
        "0b8a5de4670db4abff9fda33b67c6502.unity3d 0ba39208a380caa62e793955df438e92.unity3d 0be469b6eb8c8d250451d700c9f01cb5.unity3d 0c17a678f2fce62bf26daf58fcebf23e.unity3d 0c4da1405324de2f42a5b23d27bc63e8.unity3d 0c7d69f889f3843585e588ade8d72e6d.unity3d " +
        "0cc1f36a90cf6abd3eae4b5c5b2f45c7.unity3d 0dc166e34ef5b3a3cac749eb46a7276a.unity3d 0e9a2507ecfc2aee488c576b3d36ff28.unity3d 0e9c0fc6286e32d706af9e0c93680399.unity3d 0f2b769de60ce81a43d2ea99449fff21.unity3d 0f72a0f74ee61f656c8f8236d8077180.unity3d " +
        "0fcbe9fc681b56a7a0722e4bbf928484.unity3d 0fd67f80f2dcf43adad52e270e75fafa.unity3d 0ff7bc7b445402b2c18e5cf91d3b77c0.unity3d 101dfe64c0351e0689c9ca675f5c5f8c.unity3d 102104ae7341d13d0a3bac362ce1c90f.unity3d 104ca20336d7ba0b395ba38601e9d10e.unity3d " +
        "1075259c8d5f3cd0c8d1c1a4cb0beb48.unity3d 10775be0c70dfb7d02c4fa1bf7491edd.unity3d 10f61af92d09f1f9a867ec7c3d6000cd.unity3d 11a5fa7c30882bb622e733f7dffa86b7.unity3d 1209a4efeeba907d7f7589ee04f45674.unity3d 12b9b03248be2c5854b34d25719f7289.unity3d " +
        "130cc2a35186fce2af21b5e11246b331.unity3d 13d2305f70c8c073a05e5614020a74e6.unity3d 1405a0068624f02a19e47071d8c5b8f3.unity3d 149748c0f0ae21a88bce6d702741dddc.unity3d 149d54e4a0a99bd2d531fd0c98cd7118.unity3d 15aeb803e2706d10a6237c28a0f5fc97.unity3d " +
        "15c4b1ddecea90e7260c7f5f644a0711.unity3d 16138c25b86adde4f5a8d5f0c84cd91b.unity3d 165b05a5e0d948eb8012470e0360627a.unity3d 17e43db03acd5ec2af0b78cc43032a8e.unity3d 18d35b2097fcfb95fb8442d34fea8776.unity3d 198212b818fdd55e753c67a267aff2c7.unity3d " +
        "1a3c57b235fe42113a0a503c121b7a50.unity3d 1a65b9f0612424a9ed1bc4fb180a8c08.unity3d 1a7c12f0cc1d4c2f31ee3d86e9c063a8.unity3d 1a8549d9f4af191125257d51c74a281a.unity3d 1aa355706e1767666124331a716c7890.unity3d 1ae2da2ee35140a54cb67c01f384d846.unity3d " +
        "1afe2921510b26debee5b493d6c9cde1.unity3d 1b313ff243d1c9b153390adaf0320a63.unity3d 1b513f789f101612f5bfd0db3b07e254.unity3d 1b5d319f0a26604a2eb8fe83803e387b.unity3d 1ba8296c2998945b940856b0a66948f4.unity3d 1baebb461b2c910fad66495e22b31d1d.unity3d " +
        "1be69c4e9511361ba5e345c9040d2830.unity3d 1c27a0b314f9f8f3004925eb6496e548.unity3d 1c86926fbe5d48598a6a146886c22591.unity3d 1cc90880f70e51b3cb941fba0b230638.unity3d 1d5fc0eb7f90d06d9d829ec2bf7e1174.unity3d 1e63a25312c407dc792b26e9733b40ce.unity3d " +
        "1f9068b6798afd41edcc349e61d372cf.unity3d 1fb41e220a5bbd0ce5c6c6d5e03588b1.unity3d 1fda496fa39d2dad2dd1e40b26fc8d59.unity3d 204d4719f74080e2cffa12c08b3fdf31.unity3d 206faec9ecf1184b5eb26da21f6a1a82.unity3d 208f927fea82dbd03953b80c7412e5ea.unity3d " +
        "20e76f7750de5303eec6498d4c395b33.unity3d 21770d24fe9f5a25eaaff01f45bb4b28.unity3d 225f3c8cbe8c42ac67d903908dbaf253.unity3d 228b0827d37d6abddf1d0f441d8d0a0e.unity3d 22aa6d122497da0613a4d11ee7a52128.unity3d 22b7d83bb1162f9ec133d4326c68f209.unity3d " +
        "22fef378e9807c5945355982032a3551.unity3d 23d49caea564ee4d2dcc51449908e5a2.unity3d 23f8bfbde76102aace56610b6953b1d5.unity3d 2469bd7b105a7fe5215e28c9fe0fcd04.unity3d 24b4de9c7085b2d07f5d8054f58377e3.unity3d 24f8681e8d619c0e4afee9fc9c153036.unity3d " +
        "24fb0a70fad9cae064830cc93cd880c9.unity3d 255f96429feb48bfde66c6ab706883e2.unity3d 2627810727e8a59ec1644d285dbe2dad.unity3d 2634331fe80266959b061c270317245f.unity3d 265b110785311d6d9019f945080ec10a.unity3d 2667c7d164eddd784938bceba8a885d6.unity3d " +
        "2672a4b4894c290d849ace438fc5ebe5.unity3d 276af450a8a3925ce29357461c1f5393.unity3d 2825916b5f5445d5d7648435277ca9d8.unity3d 283f644262c3c604c93c648956df2ea0.unity3d 284e733c5642e6e76fc67c9b972a9aaf.unity3d 28861080a7b9c7af9cb3b9c15da62a00.unity3d " +
        "2941be3a0b8cbbd0615b5277f6cd158d.unity3d 295f03a36c587f69bf0bc1a252a1e330.unity3d 29ae6209b6011eea5a5e71dd707f0b21.unity3d 2a18b113839815e9302d53888e8accea.unity3d 2a2d67d96e3e79a013f0b0e59b302cfd.unity3d 2a57be646ec254bf2b04e77207452189.unity3d " +
        "2ab924cfa1afe0c56336fb3b6a87c00b.unity3d 2ae60eea3d5da1dce28976b1821830b9.unity3d 2aebf27c16063b78f97f6e1740e21a6b.unity3d 2b2cfa96961119d34a4ffc4916ab2206.unity3d 2ba9e87d379e5a57a5bfdc751e431472.unity3d 2bba9461aaca658fade4221850be5d48.unity3d " +
        "2bf9b9605fc8082271d5bb466d9fa88c.unity3d 2c08519bff5afb2c010cc529bd088885.unity3d 2c4433e4f1c27ccbf8d02e5237e0391a.unity3d 2c4bf2d39b86ca2efd7fd86bdc7d3b22.unity3d 2c7a5fa37f293a9961290c796c62a7c2.unity3d 2c965b9d7308155f580cede468ea305e.unity3d " +
        "2cafe012e13b3deecdcf73814ce067fa.unity3d 2cd5fddcad1a07e5f0e5628ae6d80a33.unity3d 2d3c892681175ceaaf54cb17fd100d63.unity3d 2d80d7cb9e1c6b7a7e4dfd8e7d68c201.unity3d 2daf30fc566de60de9ca53341cf186f5.unity3d 2e355462cb98a0529f2dbc2230209cc8.unity3d " +
        "2e481e0be5a2da082bdaf4ec95746097.unity3d 2ea9a8e511bc70c268902fdd832b5d01.unity3d 2eae14c7e9cc0ee097de2038a4d79b41.unity3d 2ebce79e3b632c9a9401bf73ec699360.unity3d 2ed505ca7ef9c5308aed7c0229f267f8.unity3d 2edb4871fb5f85ace95fa400d339b895.unity3d " +
        "2f01bef9d5add6c81bee721f0251844e.unity3d 2f2793805a991a2f572e921d3f2110fa.unity3d 2f281da92571deadfb77f0ccdb46bd33.unity3d 2f3e7ad2a139697402d40fcceef1b3da.unity3d 2fedb4d86d439ecaa2a14fcf52f7f1b7.unity3d 300fd6e6302ab2c9e023bc3ad9067e64.unity3d " +
        "3058787c8dd11252108b25f7e2e4df82.unity3d 307e458b9d156f9745e54f20e2cfff11.unity3d 30a47a981d64b2bdd6f542a24183e7c3.unity3d 30b171981e5b9ee1085188f9047541f0.unity3d 30c2e97f59b2c7d646943d07d56cd40d.unity3d 30f494e4e48dcf14729dbaad73f8f714.unity3d " +
        "3189f2df1ab747bc73102ce1d1620b50.unity3d 3224e7633553a72882802505309087c3.unity3d 32730dc4e73e8fd71066df605211d97f.unity3d 327e79c89ebbcfc5979289a95e8260a6.unity3d 32b813a0cf5351d489be1e4c2661576a.unity3d 3314b44b6e57885d6c155f4f000f1684.unity3d " +
        "3328e58e463b1e11338a50e8af0d79b6.unity3d 3347684663cbe5a5413441fae282abe8.unity3d 3354c38932019d4a6a7fdf2c82be2aee.unity3d 33a6106ab122e1183552878eb98be646.unity3d 340f7a7d6ddf7b58ed2bfabe856676dc.unity3d 344654532c39cb0a31fab89520c06b78.unity3d " +
        "349c855be3a88c7da5622c91eeb2e76f.unity3d 34d94679237d71ee3d534485958b81e4.unity3d 34dabf416deaf6f83198ee02eba07a56.unity3d 367ed5132b3699d3edeca7ae462c93f0.unity3d 3680a9ecd64d65632030cadd06d277e7.unity3d 369d74f278465e0d3437f8b6f4ecfcb9.unity3d " +
        "37d8a7e596ac204224cf16f2b45863e6.unity3d 3838f1505705e871666b54fd344bd6f9.unity3d 38fe97a0a956ddb7c0d878b9bf32ab73.unity3d 3933c5107ab19742c88a8a664899766e.unity3d 393a7f81b4766c6fa45c07b3b076f50d.unity3d 3985c292dc324853091bb09fcec75c28.unity3d " +
        "398737de630aad891ff83946b694d945.unity3d 39b1e4befe07a15542b1beb7b43dab3a.unity3d 39fdb38c9a4cf4beba4035b393652a64.unity3d 3a6145340eddd5dafa2d11e32da3f270.unity3d 3a76d9fcbd4acfec6e7ece4377a3f4c2.unity3d 3a96f188259faaef3a5d01c496ee8194.unity3d " +
        "3aa724d1262b215c779e3b69effbcebc.unity3d 3b20a7d6bb6ef77a4982b331c4e4fb0e.unity3d 3bc992f2fbc515fd1703d98694cb5a09.unity3d 3c22206ab18f1a9bfff8e8524ea05963.unity3d 3c7fd4621891b0d9162b9271b3423e1b.unity3d 3cb53cb7a9bc5580b104b4fe10006f1b.unity3d " +
        "3d2bac9d67913fd089d9bf5f713ed91a.unity3d 3dc88c0213ddaba01ba7adc915bccab8.unity3d 3e331d9c53643984432c4f760522a6ff.unity3d 3e5b0d689b020acf8fac82d3d4765d6a.unity3d 3eba1b26c19d2639abbed263acbc4427.unity3d 3f09a6b70038aad76bd23c32eda6d753.unity3d " +
        "3f83d22cc568c973d717d96e44ab4b1f.unity3d 3fcb9eb6ecd3418eee1424c900f33eed.unity3d 400460a78cbdd7e5e1ee0bbe57f2f027.unity3d 4042aac76ca4f3c8f1fe856ddd86ee2f.unity3d 40ca9159b281ef3d0d0a556d008dcd20.unity3d 416a4ef327d2869a008727103716504c.unity3d " +
        "4188a54e1f325a1235557c4568c66884.unity3d 42bd2ec99a12e5c2427bf1cfc59b66d9.unity3d 42d9a9c46554086d06a8545060a04b51.unity3d 440816a3e24fda8e8fe721ae86ba5f5e.unity3d 4446a7574d94f909cd0898dbe0ecd855.unity3d 4452b1fc2709f409f5737a7e0f253ca4.unity3d " +
        "44ebc23d399cca14c0b1d2c33446db88.unity3d 45260c5ec58dbb65c85da510ee8aac97.unity3d 456a25676554c3df81f244f5789405cc.unity3d 45c81859d8630ba10e60e84d1d14f822.unity3d 45ec07504f3014dbdeaaf15f30aec619.unity3d 460cb9b8c5687bd074d43ae3dd975056.unity3d " +
        "461ba7151435304ed70f336232ccfd56.unity3d 462bbb7df88881ea647ea09fe5b5a59d.unity3d 46a7825e6e311149f20bcebb09c80aff.unity3d 46b6ef09066fbb440293d4e933f14e58.unity3d 46d20647c4aa80dbf69dfdf7185e41bf.unity3d 46fcec3dba9fff9390518b4ccd30c9f0.unity3d " +
        "4738ed1e59fac36421defd5883e4c0eb.unity3d 4786b8c82f0b5ec7b9d10e17a5f0c2c0.unity3d 487d1ff3b7d34ad93282be885b5b88f2.unity3d 49edd4467611d41fcc0cab1e9d5440f0.unity3d 49fa65ac5ba00a381ef676163e8414f0.unity3d 4a0289bccfdcc400e21d379b55a60a4f.unity3d " +
        "4af6ff278103968506b4981ab27c5dc5.unity3d 4afb1f3935328e80d17ce3403fea3e4b.unity3d 4afeb6389f76648964ce9d906d8f896d.unity3d 4c0d6b9ff7fc6bf9a37a1b2457b4919d.unity3d 4c2de84d59ae88b079ed82d0f303d029.unity3d 4c451a460e1d90f86c42869bc344e4e0.unity3d " +
        "4cde650365d3bd46f0d9f2efbc1aca58.unity3d 4ce35708303a982f3495a89293273bc2.unity3d 4ce8b65b6f715b5498a59011a1082b50.unity3d 4cfa5ac68652e55fca86be9f7addc4fc.unity3d 4e1d3994e748578bc6ae652b2782baf7.unity3d 4ea75241d84df055dfd4e352272fdc82.unity3d " +
        "4ed84c0210cb71e43006e4c0369f3d7b.unity3d 4f769b5e2a9a763a121af56844b34d42.unity3d 4f9990eca94ff46bfcc6965a466ce8f9.unity3d 4fbf59399d352551505902d7ea068ca6.unity3d 50904817f87647753bfbb129608ac6d0.unity3d 510e9fec978a3c18dd3b415f18f3f1ef.unity3d " +
        "5114972524842dae88a53395b254b765.unity3d 51b43978b69ff96970140d8265c4ad91.unity3d 52213bb1747bd6b1a849cacc554fa13b.unity3d 523d2ecb7f1bcdb3448ecbe124f396c7.unity3d 525269dce51fd5ba24c95122d2cc90d5.unity3d 529d1224bc552bcdda7f965833775d5f.unity3d " +
        "531a71d49217fc37377d59b34255d9f7.unity3d 531e4448e6ea3e7cf15315443cbdf539.unity3d 534be7b2497653a2389c14a0e8a3dac8.unity3d 53744ff4ee86f6ec4d44a96f07ee4300.unity3d 5383ba5088ea660d1c02b18efcdf7e1e.unity3d 53c2cb05e69c6ebaf1175338b13c1567.unity3d " +
        "53fb0c7c308091dbcce23ab9512bd5b7.unity3d 540fbea5c58b0fbdb56bc8246c340d4e.unity3d 5435812ea9ad394c67034c23c6f45f37.unity3d 546dac613a5a8f82f833011d836fd909.unity3d 54c013eff3bd5ecee92124bd78413f4f.unity3d 54c1d26bc80c8d51d6b9e15ffc4d4386.unity3d " +
        "54f90009f63fbe8d5fef9b0d400e9ada.unity3d 55490883bd0959bd189214fd7148a24e.unity3d 555009f8d403f9baa3cb7d2ff273017d.unity3d 555eb70987fda32d7cba214acef49eb9.unity3d 5563d82eeca5c04b9432a2cfb94a50dd.unity3d 558c0e862b1113d82ad52e43b8ce50f2.unity3d " +
        "564fceea1d6cc0429b0c1b0828c51280.unity3d 568e0214d2e74fa89110b4f095be507b.unity3d 568fa5dd3c0c1b41decef066a3da6a45.unity3d 56d6b3198f26769b5fab0eb85600675b.unity3d 57652390cf0b027555074011c2ad91fe.unity3d 5767311818f59f085c9ab0c54d2cc7b9.unity3d " +
        "57bbf74610f5eaf05f943572331e28d8.unity3d 58af4627b7404100a1bbbbcc17617246.unity3d 58c080cd8a85ea1961e0cab0c7688bd1.unity3d 58c5bdc55a64f2437108aa1d3e75c173.unity3d 5943c60eb437f55f46f5f96abc91f274.unity3d 5976309b104f966c0393439c0ea796b8.unity3d " +
        "5a13ef16acaf5d37f195c6918af9f4a1.unity3d 5aa565ca4735236c956825197d158496.unity3d 5b184d49416378218eacfc3fe8ba6b2c.unity3d 5b84b709ffe8827fd934731b1d35728c.unity3d 5bff7161df1dff76b21008c1cd432de9.unity3d 5c471aec61428aec1b230b4726e46dbd.unity3d " +
        "5c64778a06df46e547058f5a8c59a7da.unity3d 5cdf335c2703f6c70d9f27c0be83e2f6.unity3d 5d1300a9c5e2ba6c1423dca089f0583e.unity3d 5e4697017865c039916770c110939fb0.unity3d 5e596b942a0f15d4d0d88bbb61f03908.unity3d 5e8fa2750bbd867194907171f09c4ae1.unity3d " +
        "5f48c03b2b24be93d63362e6139ce989.unity3d 5f5db89e60e643411fd43b7160876cfa.unity3d 5f7f5be6898ea3ec0a959a2e12dae3d7.unity3d 5fcb8fcd2371eb77a1530fcea3ee638b.unity3d 5fdc3bdf9371f5ebb514f0a39d4b6062.unity3d 6057d4a57d14b139f986f19e8da2d5c6.unity3d " +
        "60ac4f5b3d814d708ed3ce684fb2095c.unity3d 60b6cb28a08c859300bf637d9cc31789.unity3d 60cd026c039be8e2826afeede6ad2f54.unity3d 6101c4b45867c9aecc5493e16ff131fd.unity3d 6110ef4e39cefe21626a9e00047a5d4f.unity3d 6132804576146dcddfa04224ae9b587c.unity3d " +
        "618a8d7a629bd0498fbfa3a1a108c4b5.unity3d 6243bc9d84b86497654d3c21fd1cd555.unity3d 62644312c4e7398365aaf6ebe599d06a.unity3d 62669365fcb7a94ed6f4d375578d24d1.unity3d 6298c4714766b2739847712c5ad5836d.unity3d 630326f7a0a0ffbcbd4fd92c440b6075.unity3d " +
        "633c1d5bf2211dbfbeb4df99eb912418.unity3d 633c6a2b0a38c86d6ebf20ab43573534.unity3d 6478f7286518917d94e0a9bf6d99f596.unity3d 64f43fe701ed56beb2cc6c7cfa0d620e.unity3d 65d8ed72bad687963c681b4344f95c77.unity3d 661886921042dc80b18f83c9fe3a3041.unity3d " +
        "66d1a1f5feabf40c0ae8a9f91d63691b.unity3d 67468c270916894fa09c60f0c8b75e09.unity3d 675c99bd7a36a429ac8bc5a0d8cce421.unity3d 675f18f20eeff2ffe90f9fa66766d354.unity3d 678d2d770d8d72e45a8007f8b7841161.unity3d 6858457dfa9470194731f87e6c178cd1.unity3d " +
        "68b328d887893f98f0a748fbcd853b5d.unity3d 68ecd660dba673de3e21cc4574707c8f.unity3d 68f62ff2c4dcd16e47410e5a69086e45.unity3d 690ba72a7c1d6247f1ed75649517c345.unity3d 6928e17dfbe9a6d1c68a71d197517a6d.unity3d 69768c7330612422ae6699e4882862e6.unity3d " +
        "6a414b766371403a784dc3499483cf13.unity3d 6b1b3da65d61e65fd1adc3aa6332d1ce.unity3d 6b959dce7fc2956d7a3ad85745617bc4.unity3d 6bd78f59acb167c9ff7fb100985aa984.unity3d 6c14778e809310a38603b3360dd20d90.unity3d 6c6efda099861fdd1873e901b953a02a.unity3d " +
        "6c9bcfd8f08fcd8a951c28b2dccf5e2f.unity3d 6d208447e2a60ba0ea982615cd69250b.unity3d 6d8da38dd6ac13f37649eefdc788908e.unity3d 6d94c31f44ecc8e712cf4f9ac7b670e3.unity3d 6de31e811883a29cabbd928a8baf30e0.unity3d 6e0844590dbe4e40af01bf761675638e.unity3d " +
        "6e414780320369dde78f7175edc06cbd.unity3d 6e9545f2bf172f358fc7d03eca39f7ef.unity3d 6efde1199ae0cc097df11879dae69ab3.unity3d 6f2e62f4feca4c66f3ca757a513ff15f.unity3d 6f3f41cf4e96da2dbd11c1b0b223a56e.unity3d 6f48c0f354664be822ce0d3443e22330.unity3d " +
        "6fe79140775cc0a0c6fec3200d36aaf4.unity3d 701488b892a915470103d53015ce8a92.unity3d 70c28d4fff6a5fae516cce7fc172bcd1.unity3d 70d0ff2f9ef7d8ce7f4f0bbe88df9715.unity3d 71e5632f1a6d23734a20aa8f1beb8686.unity3d 7216799b183c8900b0a33a808d4d91ac.unity3d " +
        "72613c4cd13b2393cff7d318935e16cf.unity3d 726e9a826678e736ce9524397891d904.unity3d 727572c97c6618185acb10c09aad8950.unity3d 72827a23b656b54816415c7b441bb43f.unity3d 72c895e5941e0b810bc7a2af43207544.unity3d 72ffcc7dce7f33b61ccc32387dac710d.unity3d " +
        "7363e4d6ad7d8d28d60a8e02b0bcaf21.unity3d 73821ae107d04dd99760832a71c53cc4.unity3d 73cd1015df613f8c0977d39987b2dac4.unity3d 73f2a647d4fda91369bf6336b687b7aa.unity3d 74707fe8ffb3ae36dc375689f6870492.unity3d 748df3120aad35d0a79c4f67b16dfed7.unity3d " +
        "74b194cf88d0bc027e452d5bb09339bb.unity3d 74bd15f0deec5c8135208ff50562d968.unity3d 74d083fb6fc944b3f94ff53840f29ee3.unity3d 74e4cd1580d3a2163c3dc4d024de42ce.unity3d 74e589d4796779adfef423cd4c193082.unity3d 74fd03adbda1aac09531d861a1e2f60a.unity3d " +
        "751125b2a4b4555abbf8b6f3ab31755f.unity3d 75969377c7b4e2cea921317d49048e5d.unity3d 766e1f759beff208fabeb5f48aff6d06.unity3d 769522cf46e6cc6249e5cc2f9d7bb3c6.unity3d 77161b6b3c84de53562146777bc83983.unity3d 77a43a6b9037225207a82a82f3606cab.unity3d " +
        "77ce7fb5f43560f4664b3ff786a57d71.unity3d 7876a450cd449f3b511d76799c2ad53a.unity3d 78c4aec7fb5ea1343cfb887ad13ae0f4.unity3d 790e36b5289c45e2ad60b0ee24a45b9f.unity3d 79616139228a01634ea6bdb63bdc048c.unity3d 798f1b994342dd94bc5b42f1d1aec262.unity3d " +
        "7ac5a599487b06c70fb4a1656df53a39.unity3d 7ad2a2f65e4dc4d1e3522da260befaaf.unity3d 7b175ba78e13d3460975bf5557ef461d.unity3d 7bec3d25c2b15c5d9d71542bcc6ec031.unity3d 7c328abfd6ef727215691351657337b0.unity3d 7cf15ea9089fd009a1150056e84b25dc.unity3d " +
        "7cf1e2405704d3495e4b0b9ab7c70a65.unity3d 7dcaf0c8083d13cd600c18f0585a204c.unity3d 7ddd1b92e288db7d64d28cc10bf8212a.unity3d 7e3ebd3fd6f14f955d989b17ea98150b.unity3d 7e9b7d51bc6435b7845077c5f2a9d441.unity3d 7f0cf1b8f319138801aef4e6e1d7da2d.unity3d " +
        "7f797c457ef8aee552b4074d43e22d36.unity3d 814924364ce139bb487d5bfe83380911.unity3d 82400caf736a1187dcbb3d03e50686db.unity3d 828c19aa8f757147dc4b7a3ed345f56c.unity3d 8293efd3390dd98ebf28c2689bf1fa62.unity3d 82a5b903bb43ed569b365fbab2e730d1.unity3d " +
        "8316d6b45a5d1d2012c0050c22f237d5.unity3d 83471b6a92432acf2f54048038f083e2.unity3d 84be317999b20e15f2bde2efbf95792d.unity3d 8503474c1ec9dbb454e0a1b6f0eca01c.unity3d 8557ea25762ac258f01d4ec56a8f2416.unity3d 85eaaba6c455211035383f22bac23614.unity3d " +
        "867c0c15dff88debb3599f64479488e9.unity3d 868ae81bfc51ce909ac9271f67189fe0.unity3d 86b14bcd72474602b2c17bd02ba91b86.unity3d 86b99b18ffd5eed580bda5053910a809.unity3d 86bbc6802dbd456f9a313894ce841d48.unity3d 87b3c94acf2c7d2645d6b926041e9a3e.unity3d " +
        "88b443f69afd6a8214877b028b9ba7a3.unity3d 8978720eef5ec516da53e4b2425b3363.unity3d 8992653cdee5e15b53a6d6aed8cb5b18.unity3d 8a6a76b88c806b66bf7d52b1e678e187.unity3d 8a7a02d44056094765ad41df4e421c03.unity3d 8ab867732f3670e9329ddc264247c666.unity3d " +
        "8b794df264702d0377639f3719ec6734.unity3d 8bae94a288e2f497e3a3b1e3ffd024d7.unity3d 8bc8f8e430c792f21dec2fb3a0614bd0.unity3d 8bd118dbc5bb26fb848dc994ca7c5559.unity3d 8bd18ee27ef116c33ff0b6f7db57853b.unity3d 8bd7ff4f818a9350ab6e2f0a8c6146b4.unity3d " +
        "8bf80d17ea77439528a28521397bbfd9.unity3d 8c06825fc662d18031f577e756098068.unity3d 8c32f1096a391dd275486d89997dd6cf.unity3d 8d102b2cb04c2ee8e7cfe2e64957a0c3.unity3d 8d617b4e7f7256371cb9c99e0fe59a27.unity3d 8d66651a0cf2c979b649c76f859575a3.unity3d " +
        "8e0f33ff579dbc73f549d736966f5665.unity3d 8e5dd8837704a7f68bd2f3e3a59c199c.unity3d 8e74dd45e3ff8d44c3496010c9b4694b.unity3d 8f01d5022ed71d2e93e997b46e994592.unity3d 9159801da20db01a50888cda9390e007.unity3d 91f7f9e05ee9ebed84a2904f4646d09c.unity3d " +
        "923dc79ed504b942f971082f84ee7899.unity3d 9252a185899503a18c055d7f115acf06.unity3d 9269b760ae55c00088d2685a9dd26b51.unity3d 92da3bdca40a23848a62effe3e2a2a8d.unity3d 92f8d753f517ac9824224d7b6079fa29.unity3d 93518eaf5c2f488600d423b543010e5e.unity3d " +
        "937def241ded290c42dbd498eeb1892e.unity3d 9389d709be6fe624bf29638675eb17fe.unity3d 93a422435a09e4343cdd3219e8fbc7d9.unity3d 9495af7f72f47672cf5cccb7592b422c.unity3d 95feaa53a2e8d1788f5bd5182dcc7d82.unity3d 9678d3b6253f1c2b30a0d8edcab2b059.unity3d " +
        "97073dad3e95e6b8419ba96bb9d1677d.unity3d 973ce181899b1490d69c5d54f4b9e550.unity3d 974e3f43d0e9aa156cf2cd9259569181.unity3d 979a9ec47204b193bc5904b34eb208b1.unity3d 97ca410cacb443481e2fff037e5c4d0e.unity3d 98da6971d47f0369e94fd5693352bc3f.unity3d " +
        "996a96d1c2126e0ce00c5177ab666d5e.unity3d 9af4218524419fe779cb90ef74cc36ed.unity3d 9b169fdcc04a51c661dc6ab9a4dfe644.unity3d 9b303f81d2a0253dca1a7f387fa5b9a1.unity3d 9b743be0c9505afb5cd454d477772c86.unity3d 9b8cf67438b748b8db3587b4a5093948.unity3d " +
        "9cfbabadd341cc2470fd6fbd473d7359.unity3d 9d207b7c5a89155d92fca26aaea44bae.unity3d 9d30775ba8a4046d8fe4ad7ed44e775f.unity3d 9d313f00036512ede4470a18982df75d.unity3d 9d3dff3f03aef6158618b0323d9d033e.unity3d 9d45fcc553ace8b525307513440377dd.unity3d " +
        "9d61bb702137778347cada2eac1ac0da.unity3d 9d8583d6fca1e231d6cb349383539973.unity3d 9d9d9566f06a3c183b25d59a527e0368.unity3d 9de3f2c1bfbf492106ca75d8ef00b7f8.unity3d 9e0cac5c4330d8ec4d15aabab026d44e.unity3d 9e1b18c39b63bba6b562f37574ee3378.unity3d " +
        "9eaff9e06d08ce8f6d94dc2fb1386923.unity3d 9f25b1e97fbb26d8d7a5a10362a2a0bd.unity3d 9f44725be3ea744b0a37eb1a49ac4945.unity3d 9fc6c7a51c935c8c974972c616ac8720.unity3d 9fe28d0980d8f6fd18280c25c1426b6d.unity3d a06ff52502e7eeef0f06b7c10493cca8.unity3d " +
        "a08f19f8491d2d33fc906a09483d8ace.unity3d a0b50fc118669c4161e090fb560719d7.unity3d a0fb1fcc0aff6834ad681da1a2223a10.unity3d a1584788f0fdbab11d6bc4e54aa33bf4.unity3d a178d4e78a0d8bbff96a4795a5932f10.unity3d a1db81d2423ca3072112b5cc9ef225e5.unity3d " +
        "a2170e15a925bcef95b659343330bda8.unity3d a26038113943d6633f0849040d92f511.unity3d a2925dcd1177fad0d37f88611f2e8186.unity3d a3113f0cea2d189a0467bbacc3babbdc.unity3d a322bdeeed5ab46e5759e3ac2093d32a.unity3d a370c3219c2617128cbc54b2630b5f09.unity3d " +
        "a38f0206bc2cd9334497ac54c54132a6.unity3d a3aede8f16f3b9ebe00da368829308af.unity3d a45733e6f571d8c47008ffc60c21b66b.unity3d a493c5adaf1aacafe6fb4743bb08370b.unity3d a4a196a85aacbc670e12801eb6c59a50.unity3d a514382a4b8dbf89da18806571d89675.unity3d " +
        "a541b6ebec0ecf308e036e390cf1c2a3.unity3d a5533f1a07bfe7c23298ab4cc9624c0d.unity3d a55a2b14b4e72f8509ac9112488066a3.unity3d a56a78b64a98fcca3803bcb2b2d5d2ef.unity3d a5895bf9ffd3b7785cfff8a9e6ce42c7.unity3d a58b650a29a4b290b8ec09f19d38673b.unity3d " +
        "a59318e4a6aacc55f98b661820c60dc7.unity3d a5b79a17a421cc485bf62da7054c721e.unity3d a5c1e9d3b7f84c2a9e6d0b4f8a2c6e1d.unity3d a6224e5148055413b23b1ed47a339966.unity3d a702cba25b41fa90b782e084492bc36d.unity3d a70edcb4c188abc7a20f2bf9c5b3e4fd.unity3d " +
        "a725176d38144f8122a928419ec998b9.unity3d a7794b45ebbce85f09ed1c72e89de9cf.unity3d a7c0bc2423bb6385703a836f0fe90e6e.unity3d a847027e39e6a6ed5cecb025025e2428.unity3d a8665cf59bd9301a4775b8db073306d4.unity3d a8703b7f58b33cc117072766d5a547bd.unity3d " +
        "a9b86e64ffb6c21b3f0e61ada5066517.unity3d a9bd32bfa94d72162fbd878e396a0272.unity3d aa12680052f1f67e52354a7dd1031141.unity3d aa1e85b7c5b44cdcf3412cc8712d1f6c.unity3d aa2f1ad73a00455f80e44093948379c5.unity3d aa49b14b7ffa8d6b88d61b7b7992e21c.unity3d " +
        "aa753e692389559b008441c9850273d9.unity3d ab24f670e541e5c0efe554e5ff44a150.unity3d ab4ea138fe1bf8bc4e6be6ededef1d35.unity3d ab7d15b4fc469fee751fd5822d55f427.unity3d ac24dc2b0f0a4db31ab3f6d9fc0e2a13.unity3d acb15858fedd2467a1c0ce97b2980977.unity3d " +
        "acb78c6c2f17449435a8606e5d7f9523.unity3d acd5f5ce11dc65e43319ce3eeef2c9aa.unity3d adff15189b0cd24c5b462492fdf9575f.unity3d ae3f2d48c6b575cf071d6aabae3077aa.unity3d ae79a4e5a1f6a4b4edaac3f9bc8662db.unity3d aebf956293e7b843d25177c452c64558.unity3d " +
        "aef94e75d346532c53d8aa961715b271.unity3d af2f2c10b4c59710d16fa9692457dc27.unity3d b085fdfe3d91fcea452171de5d26b2d9.unity3d b0b3bd3304fd007eba334aa320f47e78.unity3d b1b021c300f1fdba4c42b1668b029f31.unity3d b1c5d7ca04883c9f40c8bb0e3862e7c9.unity3d " +
        "b1c9e217d68d369005e9e78a98e47466.unity3d b1fbf936ea68d0f4cc5574439b375d4f.unity3d b2e0b0a13f30a7b9d3ea04e074e490e9.unity3d b392cdeb959991343a0963d402adaf4b.unity3d b3b4e856c166de204067c4d28acaffee.unity3d b44c6f90ecd459ea0504183008d191a7.unity3d " +
        "b4983af0506cedb726b14db00f59dde1.unity3d b49ec72afe5ab7c42035ad38f818871b.unity3d b4c41a04ceb2993a23e5bf4f5a6bdae5.unity3d b51ed9bddfee326edb703122528f3811.unity3d b53616f7cbae547c6369b3e375937dd5.unity3d b5dd5ae3f7915ac3398cffb78d878d3b.unity3d " +
        "b5ead451b8e97b0c4c2b7c9af8d567c2.unity3d b640ae39c5592d9591ba71ef10461028.unity3d b67b3dad88224671e4e267be312feab9.unity3d b6aed3ca4184530cf841f68011ee1e98.unity3d b6f29c60a6257370b4261c97bd9f79b1.unity3d b79be75e359f17633ce4f3b788b3de8e.unity3d " +
        "b7b7075b7041cc9db1a00738f1a1ec0c.unity3d b7c1e23919d607a15a50e8d5786551df.unity3d b7e2a89a8cec743dfcf5c06af1268400.unity3d b7fc3ca09ee0aeb0a02416b05b8bf682.unity3d b7fd2a2f3bde47a09d4d3550b64587a4.unity3d b84e4725cb5167bfb2afda2acb7c6edc.unity3d " +
        "b85fe7789b06e1a106e58628fd804e25.unity3d b8cb47b728540dd6ef4484af0cfb4fff.unity3d b906cf8e8b9bed17402a2b802a22746c.unity3d b9c593069bc9a783ce28cdb597bc60f9.unity3d ba1ffb50f818e636b305f02f6303d90e.unity3d ba8285fb798baf4a926af9c80248fc75.unity3d " +
        "bad3fb96f2c9d85ee128825bc6f8b284.unity3d bbc7c57112c65339552c2112796e26ae.unity3d bc714711c919bf8f9c030155e8dc3a3d.unity3d bcb24eeb28371588a71ba501d14c7c34.unity3d bd586b0738bbbe68e312012fdba25145.unity3d bd7f58560ceea3b911cf397b763a5877.unity3d " +
        "bd93fb52a67dd11f89843d51d0f092a1.unity3d be784147ef934a5602ef27baa7159fc1.unity3d bf038435e30e3156ba7c20f3f3b9f291.unity3d bf5a82135924246cb7bbd15c1c650ae5.unity3d c0fa2f3e09bdc65a6f935b8b84f74bf5.unity3d c1b83be4ca14da573a2dabc91b47ed9e.unity3d " +
        "c275330fd9c03a3a8833071c8a2c3d7a.unity3d c2a4a59849bfc762747ba7b4d4d5630f.unity3d c3094bfa7ade7692182385b798d296e6.unity3d c30bcd3685b5fb88781ed7a577234bf1.unity3d c394b609a4359f65efa17fb6060c7b09.unity3d c3da221657f4163d8f124a01a689ae9e.unity3d " +
        "c436167eec70246dadfc3abcfc972704.unity3d c45b934d29e494ee9faa4d8d14ca2f89.unity3d c542288e8266d9060910bb002c20dc69.unity3d c5695b35b14dde88604be88bbaa1aafd.unity3d c57155025c9886e9a0cdea8b8a1108cc.unity3d c57fa5a9f82a1ca75bdc344f45add907.unity3d " +
        "c5ca288b25abf96b32924cdb377a8e38.unity3d c5f21de020fe3acdd5463657b2ec61fc.unity3d c616acec79f15a1f2dc9b03a93a81672.unity3d c6d1ed4e72e049c2996f7dc88d601ac1.unity3d c719528aae0021878f0e8662320af15f.unity3d c72e17fa40808cb37bd4f98436bedb52.unity3d " +
        "c73b3de9599b484b8af0fc4372c42150.unity3d c79c08950d648093c4f7c25900dba593.unity3d c800de1b5cbb8d65ec0feb3e7d314004.unity3d c8f4f58b597430dfd192f6cd515467fd.unity3d c8f6360412fed0f58ad6ade9fef7f4c4.unity3d c918f457ad6fdc93a8885d7370e599cc.unity3d " +
        "c92a464fa4a66f8225354b4d17dd050f.unity3d c9462cee775794fa016a5b678d7742e2.unity3d c9686c0a7a7864c52fad476c10498393.unity3d c98716cb7dad1ff7883642cd9fa9edfb.unity3d c9d16213dd16565441d58a6fd4edc0ea.unity3d ca271bea5ec4029450460fe36311833e.unity3d " +
        "ca4947936330d1fe468a4db79015f43e.unity3d ca981f1671945198c2a11cd77b780ef3.unity3d cb3b0cdb54bb1280a480a1b9d2e84447.unity3d cb89f37855c5e1693eec6779933c1c60.unity3d cbc69d4b2bb7209881c664042faf7924.unity3d cbd935c8095c3a60147760596e6bad93.unity3d " +
        "cc8a374b69772223e1b89e65b1e086e9.unity3d cccd402121ba55cc3277d09947e5b519.unity3d cd09a3384d8e3bc943796db5880f3df3.unity3d cd947bf216f11871b8ee8d127f4a1ca7.unity3d cd9ccbf26406ac8a6df42eb55871d3b5.unity3d cdcfa46944c86204196475a721b72fb3.unity3d " +
        "ce36722f63805d83c38b127ae4524485.unity3d ce4a36b5d2583fa3180a8021c257d58a.unity3d cef9f865262c2f7102b142b0f6bd39ba.unity3d cfe6af9dd70e4ea4ea539a54d084b3d0.unity3d d031d1681367a69570f00a054e3827ec.unity3d d0d0a479f7e66dbb87a98b57ceadc8e0.unity3d " +
        "d1371cb6e26661dabbe03e063613019f.unity3d d13e9046a3fc767379e3939f183aa8a7.unity3d d1dac1f85f8fcd1dca9f720530490d75.unity3d d248b906566259d1b449ca934ea4e399.unity3d d2dd03307be1f45f8b4e6d53adc2b434.unity3d d31808c5dfbc68a1555f510f665fb1fd.unity3d " +
        "d329a2c245ae36194309f96f1a7de1d5.unity3d d339584bfa333f0f72ea2fe7e77180fb.unity3d d3dbb031101eddc481613859846abace.unity3d d3f35abe26bf9f77e7d7df411ba642c1.unity3d d446e2668a0a8ac40a6ca243fd6df55f.unity3d d46c18d27db7f1cf146509c2a5e68372.unity3d " +
        "d47aa2fffad14fde1bb1086b33113bd2.unity3d d5c7667fe3586ce8512628597b5402bf.unity3d d5d1c4e97a612236010ba3e0f9857501.unity3d d5dbf362aa66c643d060656b0c2db5da.unity3d d69de180a9b23f5086bf994531ca9610.unity3d d6ce54a395690fa51ebbcc0b952d0d6f.unity3d " +
        "d702f23ade52da51036e16784ad12523.unity3d d791935bc22ad580f3174647f3756a5b.unity3d d7a22a7cbd05007bc3b3e8c1120c173b.unity3d d7d55ddd2bb55605b18a507370e6ff9d.unity3d d8638f0432048a31bd8eb70c495c6a0a.unity3d d8b1203e49310fc0c14521f0029c06d9.unity3d " +
        "d8f0f950b90181f4f012751781c9f22b.unity3d d8f25ae902c71f6d2a59a40aced18ef5.unity3d d9573587b2c0b92f021d1f998fa0287f.unity3d d9cc92d0e1e0fd538b1e6dff0bb9b932.unity3d da1ea4b4cd4e3d091308644813e89742.unity3d da2154a17db11aec78ca9b29df7048f6.unity3d " +
        "da246dd22ca896a5b17623e223d93cc5.unity3d da9542eb3e2797c88ab0379dfa8668ab.unity3d dac1a51533cfeb922cb8b0a65498f360.unity3d dae4d804d8bff89a9865841802c6f5db.unity3d dae71e0e1d65d33d81acab8119ebee62.unity3d db42f6416166c6df21330b1b12bdb76e.unity3d " +
        "dbc0eaac20e8e1fc7ddf264c1468edc0.unity3d dbeb5064c804af833b41526c4e9c9fb0.unity3d dc65bd9a232a16e993a1859cd659f62a.unity3d dcaf65ead6b647f6c81d35f8132f95de.unity3d dd2645689f59776ecfff0d23c641c645.unity3d dd32bacbc93e2662fd71daece7b72fa1.unity3d " +
        "dd35bea775089e407e4f3c06218a2eba.unity3d dd528ab83809abca0bfad5cd53890a9c.unity3d dd55813e7d426dd449dcb806bde0fc1b.unity3d dd6b84b5b6993a72faecf0a4a182b76e.unity3d ddad462182da4a89906e6795954138fb.unity3d ddaeed417d87b2b2860aabeb32d1940a.unity3d " +
        "de3ec12095b5f632d860a6005b158c5f.unity3d de40db270cf324fe61f8e32b903f01e7.unity3d de4fce72fd9080b03d3e4c2021205d80.unity3d de6a29dc874bdcaf41e030cb132c787f.unity3d dedf07e7a7457218159b5b11fec630c1.unity3d e0517fc2e013b499aff197e5c0e6f048.unity3d " +
        "e06bc1afbd1438d2ef74d198ef7c3b4f.unity3d e0b4483fc876bf3c8389d2ea9cd0522e.unity3d e13d5d2975d950c9cee62c958301f75a.unity3d e1e7851fd2224ee840bfb6a4d11fe88e.unity3d e26b118835d692d5da20d790ec6f4952.unity3d e40c5a7449f1c317b9433f116a57eecb.unity3d " +
        "e4228c5e4ed5207c24adc36a89e69409.unity3d e465cff179e33930fa0cef5c2ebbf05f.unity3d e48e757957c7c3929b2f7c7bba0d5c07.unity3d e49ce16d11689fcfb268a6096ce80cd0.unity3d e4cb97b909be1212cdde488f021527ee.unity3d e52024878887b5a02334d08f9b0fdbc2.unity3d " +
        "e5cb402a11f26b94c37819bcf6463c6e.unity3d e5ee5164696739e49e0825f915550d9a.unity3d e5f3522806e181f4491f51e13e51cc60.unity3d e672ad71cbd9f584b7e16f426be3e9f9.unity3d e688b5f046039246e9885f80d092e5ba.unity3d e6d56d70a47727356dc31401e9a591d2.unity3d " +
        "e73297e1b17d8c0f63a2ea21a041f0a9.unity3d e74ae2cf8000ccf86124cdc52390581d.unity3d e75aa613c738140cc880162850fffe48.unity3d e768b11d2c76ed9dee524c6a4c0ecab6.unity3d e7982cea8f1a7139745d4d18d290f5f3.unity3d e7b43a382e2a57f7ace0f811511b9697.unity3d " +
        "e893c8984562d08275ea48cc88cc15ec.unity3d e897df36f1589f175849e8e7a023f55b.unity3d e918ec233b7e620ada655cf7ee260f84.unity3d e95353439861162074300dcecabd0a1b.unity3d e981fc81c15ab086621375239a08fb93.unity3d ea375c65131531fedd3825d6c077c6d5.unity3d " +
        "eac16d99ec0f5f8e5e40a348cc8eaa90.unity3d eac95f4782d5e9f22ab39efbc589cb00.unity3d eaddd3f534bbdc3c18c5d7f4a82a7ba6.unity3d eae04dc28cb533a53df16246d7f6208d.unity3d eca42b2b728b3642fa78c48de94531c7.unity3d ecb079cdb30cdd056f3c271ae168aa90.unity3d " +
        "ed565d75538c90995181a45c9e86578f.unity3d ed80c0910d497900385edb5530e77593.unity3d ee18397035cff8cdac538ccecb927602.unity3d ee29fde0616ef9789cffacae3c6118c3.unity3d ee359c7229f20a69d63e2f7224c4645b.unity3d ee384d2361405f8f5b0aa8510a07c2cb.unity3d " +
        "ee771fbfb5344fbcb83b3e94bd4df4f6.unity3d ee7f2bdc1d9a6c7529eb01d47434f8cf.unity3d ee8f79042cb2dea9752243bbeb4f39a9.unity3d eeb9719c273290bfe0788c7a0e23ed39.unity3d eec42f077dc83ac260458bb801d1b9af.unity3d eed9086384bfa8fe57115321369567ed.unity3d " +
        "f014c5d52fe56910599b526d52e9aa93.unity3d f0284a00582ee7705277410c8f84f7f2.unity3d f04bc8c637a35b7ccad807e9f3ce08a2.unity3d f0c658d5acaee357da294a90eef23cfa.unity3d f120148ff657fe3ff1faf70aa8c19ae0.unity3d f1816a62cd788089f1b1f28b694ad1bc.unity3d " +
        "f2135bf979f4982136ab2584a904aac8.unity3d f2339e97b6bbf399f6144ce764afaf3d.unity3d f24237416e1ce2dc656a53d117889b67.unity3d f2d888a9b0e59e80b4b9957baf3f179b.unity3d f30dae3306261da8e1773c5fabc19ead.unity3d f3734cbf07006e026f87eb93d02912df.unity3d " +
        "f38693b3f18224cae73e293441a2d588.unity3d f3c049e556ce342847ab2277a0f19577.unity3d f3de736147056589c2abe072b1eb9916.unity3d f427f0a6cf7311682fe06a20437f91f6.unity3d f42b45ee06be720e90bdaf5929afcddf.unity3d f4fa9c663804ed33909e538a89c65ebd.unity3d " +
        "f63a3a88fd2b29f5888022615dd79b57.unity3d f668b9af922a4f5eff55d67a3d8377bf.unity3d f6be11f7fe03eb35b8b03d113f59f11e.unity3d f809453d407cbdeac262ad94a1ee5c39.unity3d f831643298614b9c63463ca08876b81c.unity3d f83eeeb78d3ff3dcf951e16f6e927c9d.unity3d " +
        "f88e556aeb13f39f3affc10abcce7f15.unity3d f9069b02fb173646dc05f70606641bac.unity3d f9468d1e6ea91d19bf55b4e58a47c396.unity3d f953ea5ba55d815eed71e2db71dd8515.unity3d f963e4884def42322b4daad6a911ede0.unity3d f9957bf3450c69083ba321f0108c788e.unity3d " +
        "f9ca3b31622b75e85672a353df966649.unity3d f9fb82d639b52af38bbd83af560ec748.unity3d fa43768f5e9ad0223fccb384f76fc095.unity3d fafdf1e0806003e98fff0f9fb3e26b90.unity3d fb79cc8367db045dbedc8f2102a1f29a.unity3d fba9de262773681639d195f544f81a14.unity3d " +
        "fbedb70a484cd07731153729cf1df250.unity3d fc94278113a12240616790e548491e7c.unity3d fccce97ae4430e01289bb9477a3ba0db.unity3d fcd449fae392abaf7322a90e458610e1.unity3d fcf1e7cdf013a542caf31f65f1a7efc6.unity3d fd3d02c3254e1124c5ba069e931154d9.unity3d " +
        "fde61ef0c502d4cbea8a0234dec28307.unity3d fdfd0239b123295f7efd73f4083566dc.unity3d fe36ff622542d69feeaea5f62d3079d5.unity3d fed1d88dfbd2b76a33c526ca8d7921ec.unity3d ff256b6173dc52374eaf64b2d96e9b45.unity3d ff27a570e92ba7c343dfd2d2130e8d73.unity3d " +
        "fff81bc32e0c40589e2c4d16ce457c39.unity3d manifest.unity3d portsettings.unity3d";

    private static string[] s_names;
    private static bool s_created;
    private static bool s_finished;
    private static string s_error;

    private string _root;
    private string _baseUrl;
    private int _nextIndex;
    private int _done;
    private int _remainingWorkers;
    private string _error;

    public static bool IsReady { get { return s_finished; } }

    public static string RootDir
    {
        get { return Path.Combine(Application.persistentDataPath, Path.Combine("PortBundles", BundleVersion)); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoCreate()
    {
        if (Application.platform != RuntimePlatform.Android)
        {
            s_finished = true;
            return;
        }
        if (s_created) return;
        s_created = true;
        s_finished = false;
        s_names = NameList.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var go = new GameObject("PortBundleBootstrap");
        DontDestroyOnLoad(go);
        go.AddComponent<PortBundleBootstrap>();
    }

    private void Start()
    {
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        _root = RootDir;
        string marker = Path.Combine(_root, ".ready");
        bool needExtract = true;
        try
        {
            // 版本升级后 .ready 内容必须匹配当前 BundleVersion，否则旧解压目录里的旧着色器/贴图会一直被复用，
            // 导致新 APK 里重做的资源（例如画室画作）不生效。
            if (File.Exists(marker) && string.Equals(File.ReadAllText(marker).Trim(), BundleVersion, StringComparison.Ordinal))
            {
                _done = s_names.Length;
                needExtract = false;
            }
            else
            {
                // 版本升级后清掉旧版本解压目录，避免 persistentDataPath 里累积多份 600MB+ 资源
                try
                {
                    string parent = Path.GetDirectoryName(_root);
                    if (!string.IsNullOrEmpty(parent) && Directory.Exists(parent))
                    {
                        foreach (string d in Directory.GetDirectories(parent))
                        {
                            if (!string.Equals(Path.GetFullPath(d).TrimEnd('/', '\\'), Path.GetFullPath(_root).TrimEnd('/', '\\'), StringComparison.OrdinalIgnoreCase))
                            {
                                try { Directory.Delete(d, true); } catch { }
                            }
                        }
                    }
                }
                catch { }
                if (Directory.Exists(_root)) Directory.Delete(_root, true);
                Directory.CreateDirectory(_root);
                _baseUrl = Application.streamingAssetsPath;
                while (_baseUrl.EndsWith("/")) _baseUrl = _baseUrl.Substring(0, _baseUrl.Length - 1);
                _nextIndex = 0;
                _done = 0;
                _error = null;
                _remainingWorkers = Workers;
            }
        }
        catch (Exception e)
        {
            Done();
            yield break;
        }

        if (!needExtract)
        {
            Done();
            yield break;
        }

        for (int i = 0; i < Workers; i++) StartCoroutine(Worker());
        while (_remainingWorkers > 0) yield return null;

        if (string.IsNullOrEmpty(_error))
        {
            try { File.WriteAllText(marker, BundleVersion); }
            catch (Exception e) { }
        }
        else
        {
            // 解压不完整时也要让 GameRoot 继续往下走，同时把原因常驻显示在屏幕上，避免只剩蓝屏无从排查。
            s_error = "资源解压失败：" + _error + "\n请确认剩余存储空间充足（约需 1.2GB）后重启游戏";
        }
        Done();
    }

    private void Done()
    {
        s_finished = true;
        // 注意：这里不能主动 AssetBundle.LoadFromFile 预加载老师包。
        // 资源系统会自行按需加载这些包，若提前占有同名包里会被判定为重复加载，
        // 导致场景加载 job 失败并弹出「进入场景失败，请稍后重试」。
        // 老师动画改为在模型绑定时（Ensure）基于已加载资源收集并按需补齐。
        try { PortTeacherAnimPack.Preload(); } catch (System.Exception) { }
    }

    private IEnumerator Worker()
    {
        while (true)
        {
            if (!string.IsNullOrEmpty(_error)) break;
            int idx = _nextIndex;
            if (idx >= s_names.Length) break;
            _nextIndex = idx + 1;
            string name = s_names[idx];
            string dest = Path.Combine(_root, name);
            bool ok = false;
            for (int attempt = 0; attempt < 3 && !ok; attempt++)
            {
                if (FileExistsNonEmpty(dest)) { ok = true; break; }
                UnityWebRequest req = UnityWebRequest.Get(_baseUrl + "/" + name);
                req.timeout = 180;
                var dh = new DownloadHandlerFile(dest);
                dh.removeFileOnAbort = true;
                req.downloadHandler = dh;
                yield return req.SendWebRequest();
                ok = req.result == UnityWebRequest.Result.Success && FileExistsNonEmpty(dest);
                if (!ok)
                {
                    string err = req.error;
                    TryDelete(dest);
                }
                req.Dispose();
                if (!ok) yield return null;
            }
            if (!ok)
            {
                _error = "解压失败: " + name;
                break;
            }
            _done++;
        }
        _remainingWorkers--;
    }

    private static bool FileExistsNonEmpty(string path)
    {
        try { return File.Exists(path) && new FileInfo(path).Length > 0; }
        catch { return false; }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch { }
    }

    private void OnGUI()
    {
        if (s_names == null) return;
        if (s_finished)
        {
            if (string.IsNullOrEmpty(s_error)) return;
            var errStyle = new GUIStyle(GUI.skin.label);
            errStyle.alignment = TextAnchor.MiddleCenter;
            errStyle.wordWrap = true;
            errStyle.fontSize = Mathf.Max(22, Screen.height / 30);
            errStyle.normal.textColor = new Color(1f, 0.4f, 0.4f);
            GUI.Label(new Rect(Screen.width * 0.1f, Screen.height * 0.3f, Screen.width * 0.8f, Screen.height * 0.4f), s_error, errStyle);
            return;
        }
        Color old = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
        var style = new GUIStyle(GUI.skin.label);
        style.alignment = TextAnchor.MiddleCenter;
        style.fontSize = Mathf.Max(24, Screen.height / 26);
        style.wordWrap = true;
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0, Screen.height * 0.35f, Screen.width, Screen.height * 0.3f),
            "首次启动：正在解压游戏资源\n" + _done + " / " + s_names.Length + "\n请稍候（仅首次需要）", style);
    }
}
