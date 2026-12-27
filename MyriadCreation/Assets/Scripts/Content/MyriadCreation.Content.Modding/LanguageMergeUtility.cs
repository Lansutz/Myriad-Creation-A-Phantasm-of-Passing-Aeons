using System;
using System.Collections.Generic;

namespace MyriadCreation.Content.Modding
{
/// <summary>
/// D214：语言包的模块化合并规则。基础语言先加载，Mod 语言目录后加载；
/// 同一语言内按稳定 id 覆盖词库/格式/后缀/头衔词形，名称词池只做去重追加，
/// 空的标量字段不覆盖已有值。这样 Mod 可以只带需要改动的那一块数据，而不必复制整份语言包。
/// </summary>
public static class LanguageMergeUtility
{
	public static void MergeInto(LanguageDef target, LanguageDef overlay)
	{
		if (target == null || overlay == null)
		{
			return;
		}
		if (!string.IsNullOrEmpty(overlay.glottocode))
		{
			target.glottocode = overlay.glottocode;
		}
		if (!string.IsNullOrEmpty(overlay.familyId))
		{
			target.familyId = overlay.familyId;
		}
		if (!string.IsNullOrEmpty(overlay.parentLanguageId))
		{
			target.parentLanguageId = overlay.parentLanguageId;
		}
		if (!string.IsNullOrEmpty(overlay.titlePattern))
		{
			target.titlePattern = overlay.titlePattern;
		}
		AppendDistinct(target.sampleWords, overlay.sampleWords);
		AppendDistinct(target.maleNames, overlay.maleNames);
		AppendDistinct(target.femaleNames, overlay.femaleNames);
		AppendDistinct(target.familyNames, overlay.familyNames);
		AppendDistinct(target.cityNames, overlay.cityNames);
		UpsertByKey(target.placeSuffixes, overlay.placeSuffixes, (PlaceSuffixDef item) => item.semantic);
		UpsertByKey(target.terrainWords, overlay.terrainWords, (PlaceSuffixDef item) => item.semantic);
		UpsertByKey(target.lexicon, overlay.lexicon, (LexemeDef item) => item.conceptId);
		UpsertByKey(target.nameFormats, overlay.nameFormats, (NameFormatDef item) => item.formatId);
		UpsertByKey(target.titleForms, overlay.titleForms, (TitleFormDef item) => item.titleId);
	}

	private static void AppendDistinct(List<string> target, List<string> overlay)
	{
		if (target == null || overlay == null)
		{
			return;
		}
		for (int i = 0; i < overlay.Count; i++)
		{
			string value = overlay[i];
			if (string.IsNullOrEmpty(value) || target.Contains(value))
			{
				continue;
			}
			target.Add(value);
		}
	}

	private static void UpsertByKey<T>(List<T> target, List<T> overlay, Func<T, string> keySelector)
	{
		if (target == null || overlay == null)
		{
			return;
		}
		for (int i = 0; i < overlay.Count; i++)
		{
			T item = overlay[i];
			if (item == null)
			{
				continue;
			}
			string key = keySelector(item);
			if (string.IsNullOrEmpty(key))
			{
				continue;
			}
			int index = -1;
			for (int j = 0; j < target.Count; j++)
			{
				if (target[j] != null && string.Equals(keySelector(target[j]), key, StringComparison.Ordinal))
				{
					index = j;
					break;
				}
			}
			if (index >= 0)
			{
				target[index] = item;
			}
			else
			{
				target.Add(item);
			}
		}
	}
}
}