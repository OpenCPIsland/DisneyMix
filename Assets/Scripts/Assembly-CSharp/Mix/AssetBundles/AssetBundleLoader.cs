using System;
using System.Collections;
using Mix.Threading;
using UnityEngine;
using UnityEngine.Networking;

namespace Mix.AssetBundles
{
	public class AssetBundleLoader
	{
		private AssetBundleData bundleData;

		private MonoBehaviour monoBehaviour;

		private Action<bool, AssetBundleData> callback;

		public AssetBundleLoader(MonoBehaviour aMonoBehaviour, AssetBundleData aAssetBundleData, Action<bool, AssetBundleData> aCallback)
		{
			monoBehaviour = aMonoBehaviour;
			bundleData = aAssetBundleData;
			callback = aCallback;
			monoBehaviour.StartCoroutine(BundleLoader());
		}

		private IEnumerator BundleLoader()
		{
			while (!Caching.ready)
			{
				yield return null;
			}
			int version = bundleData.Version;
			string loadPath = bundleData.URL;
			if (bundleData.ForceStreamingAssetsLoad)
			{
				loadPath = bundleData.StreamingAssetsPath;
			}
			Singleton<ThreadFramerateThrottler>.Instance.EnterThrottlingSection();
			// Bundles shipped with the game are read directly. Unity's cache only
			// knows a bundle by name and manifest version, and the version doesn't
			// change when bundles are rebuilt, so it kept serving old copies (even
			// another platform's). Only downloads are cached.
			using (UnityWebRequest www = bundleData.ForceStreamingAssetsLoad
				? UnityWebRequestAssetBundle.GetAssetBundle(loadPath)
				: UnityWebRequestAssetBundle.GetAssetBundle(loadPath, Hash128.Compute(version.ToString())))
			{
				www.SendWebRequest();
				while (!www.isDone)
				{
					if (bundleData.DownloadPercentCallback != null)
					{
						bundleData.DownloadPercentCallback(www.downloadProgress);
					}
					yield return null;
				}
				if (!string.IsNullOrEmpty(www.error))
				{
					Singleton<ThreadFramerateThrottler>.Instance.ExitThrottlingSection();
					callback(false, bundleData);
					yield break;
				}
				if (DownloadHandlerAssetBundle.GetContent(www) == null)
				{
					Singleton<ThreadFramerateThrottler>.Instance.ExitThrottlingSection();
					callback(false, bundleData);
					yield break;
				}
				bundleData.Bundle = DownloadHandlerAssetBundle.GetContent(www);
			}
			AssetBundleRequest request = bundleData.Bundle.LoadAssetAsync(bundleData.Bundle.GetAllAssetNames()[0]);
			yield return request;
			bundleData.LoadedAsset = request.asset;
			bundleData.Bundle.Unload(false);
			Singleton<ThreadFramerateThrottler>.Instance.ExitThrottlingSection();
			if (bundleData.LoadedAsset == null)
			{
				callback(false, bundleData);
			}
			else
			{
				callback(true, bundleData);
			}
		}
	}
}
