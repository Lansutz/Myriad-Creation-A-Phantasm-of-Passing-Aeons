using System;
using System.Collections.Generic;
using NUnit.Framework;
using MyriadCreation.Content.Modding;
using MyriadCreation.Simulation.Generation;
using UnityEngine;

namespace MyriadCreation.Tests.EditMode
{
    /// <summary>
    /// D203：语义概念目录（命名空间白名单）+ 语言词库 + 姓名格式模板与合法组合校验。
    /// 覆盖真实 Laethis 内容，以及罗马/阿拉伯/俄罗斯/西班牙/汉语风格的合成格式。
    /// </summary>
    public class NamingGrammarTests
    {
        private static string StreamingRoot => Application.streamingAssetsPath;

        [TearDown]
        public void TearDown()
        {
            SemanticConceptCatalog.Reset();
        }

        private static LanguageDef LoadLaethis()
        {
            SemanticConceptCatalog.Initialize(StreamingRoot);
            var index = new ContentDefinitionIndex();
            index.Initialize(StreamingRoot, ContentDefinitionIndex.InnovationFallbackGroups.Default);
            LanguageDef lang;
            Assert.IsTrue(index.Languages.TryGetValue("laethis_lang", out lang), "应加载 laethis_lang");
            return lang;
        }

        private static NameFormatDef FindFormat(LanguageDef lang, string formatId)
        {
            foreach (NameFormatDef f in lang.nameFormats)
            {
                if (f.formatId == formatId)
                {
                    return f;
                }
            }
            Assert.Fail("缺少格式 " + formatId);
            return null;
        }

        [Test]
        public void SemanticConceptCatalog_LoadsWithResolvableParentsAndAnchors()
        {
            SemanticConceptCatalog.Initialize(StreamingRoot);
            Assert.IsTrue(SemanticConceptCatalog.IsLoaded);
            Assert.Greater(SemanticConceptCatalog.Count, 100, "语义概念应形成可观的概念库");

            int nameable = 0;
            foreach (SemanticConceptDef def in SemanticConceptCatalog.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(def.semanticField), def.conceptId + " 缺少 semanticField");
                if (!string.IsNullOrEmpty(def.parentId))
                {
                    Assert.IsTrue(SemanticConceptCatalog.Contains(def.parentId), def.conceptId + " 的 parentId 无法解析");
                }
                if (!def.IsNameable)
                {
                    continue;
                }
                nameable++;
                Assert.IsTrue(def.HasAnchor, def.conceptId + " 进入命名空间却没有模拟锚点");
                Assert.GreaterOrEqual(def.nameWeight, 1);
                Assert.LessOrEqual(def.nameWeight, 10);
                foreach (string scope in def.nameScopes)
                {
                    Assert.IsTrue(NamingScopes.IsValid(scope), def.conceptId + " 使用了未知命名域 " + scope);
                }
            }

            Assert.Greater(nameable, 40, "命名空间应覆盖物产等大量可命名概念");
            Assert.Less(nameable, SemanticConceptCatalog.Count * 0.6, "命名空间不应泛滥到多数概念");
            Assert.GreaterOrEqual(SemanticConceptCatalog.GetByScope(NamingScopes.Goods).Count, 50, "物产命名空间");
            Assert.GreaterOrEqual(SemanticConceptCatalog.GetByScope(NamingScopes.Settlement).Count, 15, "聚落命名空间");
            Assert.GreaterOrEqual(SemanticConceptCatalog.GetByScope(NamingScopes.Person).Count, 8, "人名命名空间");
            Assert.IsFalse(SemanticConceptCatalog.IsNameable("economy.labor.slave"), "奴隶是贸易品，不得进入命名空间");
        }

        [Test]
        public void LanguageDef_LoadsLexiconAndFormats_AndFormatsAreValid()
        {
            LanguageDef lang = LoadLaethis();
            Assert.IsNotNull(lang.lexicon);
            Assert.GreaterOrEqual(lang.lexicon.Count, 30, "Lexicon.csv 应加载进 LanguageDef.lexicon");
            Assert.AreEqual(2, lang.nameFormats.Count, "Laethis 应有 2 个主姓名格式");

            foreach (NameFormatDef format in lang.nameFormats)
            {
                List<string> errors = NameGrammar.ValidateFormat(format, lang);
                CollectionAssert.IsEmpty(errors, format.formatId + " 格式校验失败：" + string.Join("; ", errors));
            }

            Assert.IsTrue(NameGrammar.StructureMatches(FindFormat(lang, "laethis.person.male"), new List<string> { "given", "family" }));
        }

        [Test]
        public void LaethisPersonName_ValidCombinationPasses_AndInvalidOnesFail()
        {
            LanguageDef lang = LoadLaethis();
            NameFormatDef male = FindFormat(lang, "laethis.person.male");
            var ctx = new NameGrammarContext { isMale = true, language = lang };

            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(male, new List<string> { "given", "family" }, new List<string> { "Vaelic", "Velsor" }, ctx));
            Assert.AreEqual("Vaelic Velsor", NameGrammar.Compose(male, new List<string> { "Vaelic", "Velsor" }));

            // 女性名放进男性格式
            List<string> wrongPool = NameGrammar.ValidatePersonName(male, new List<string> { "given", "family" }, new List<string> { "Adreia", "Velsor" }, ctx);
            Assert.IsNotEmpty(wrongPool, "女性名不应通过男性格式");

            // 顺序颠倒
            List<string> wrongOrder = NameGrammar.ValidatePersonName(male, new List<string> { "family", "given" }, new List<string> { "Velsor", "Vaelic" }, ctx);
            Assert.IsNotEmpty(wrongOrder, "姓在名前不符合 Laethis 格式");

            // 缺姓
            List<string> missingFamily = NameGrammar.ValidatePersonName(male, new List<string> { "given", "family" }, new List<string> { "Vaelic", string.Empty }, ctx);
            Assert.IsNotEmpty(missingFamily, "缺必填 family 槽应报错");
        }

        [Test]
        public void Generate_LaethisName_IsDeterministicAndValid()
        {
            LanguageDef lang = LoadLaethis();
            NameFormatDef female = FindFormat(lang, "laethis.person.female");
            var ctx = new NameGrammarContext { isMale = false, language = lang };

            List<string> errors1;
            List<string> errors2;
            string name1 = NameGrammar.Generate(female, ctx, new Random(424242), out errors1);
            string name2 = NameGrammar.Generate(female, ctx, new Random(424242), out errors2);
            CollectionAssert.IsEmpty(errors1);
            CollectionAssert.IsEmpty(errors2);
            Assert.AreEqual(name1, name2, "同 seed 必须同名");
            string[] parts = name1.Split(' ');
            Assert.AreEqual(2, parts.Length);
            CollectionAssert.Contains(lang.femaleNames, parts[0]);
            CollectionAssert.Contains(lang.familyNames, parts[1]);
        }

        [Test]
        public void LexiconSlot_UsesSemanticConceptForm_AndIsOptionalWhenNotRequired()
        {
            LanguageDef lang = LoadLaethis();
            NameFormatDef epithetFormat = new NameFormatDef
            {
                formatId = "test.person.lexicon-epithet",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "", gender = "male" },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
                    new NameSlotDef { role = NameSlotRoles.Epithet, source = "lexicon:nature.landform.valley", separator = " ", required = false },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(epithetFormat, lang));
            var ctx = new NameGrammarContext { isMale = true, language = lang };

            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(epithetFormat, new List<string> { "given", "family", "epithet" }, new List<string> { "Vaelic", "Velsor", "Vael" }, ctx));
            List<string> bad = NameGrammar.ValidatePersonName(epithetFormat, new List<string> { "given", "family", "epithet" }, new List<string> { "Vaelic", "Velsor", "Vaelo" }, ctx);
            Assert.IsNotEmpty(bad, "别号必须来自词库对应概念的词形");

            // 可选槽缺席也合法
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(epithetFormat, new List<string> { "given", "family" }, new List<string> { "Vaelic", "Velsor" }, ctx));
        }

        [Test]
        public void PatronymicFormat_RussianAndEthiopianStyle_RequiresFatherGivenName()
        {
            LanguageDef lang = LoadLaethis();
            NameFormatDef russian = new NameFormatDef
            {
                formatId = "test.person.russian",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "any",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", separator = " " },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(russian, lang));

            var ctx = new NameGrammarContext { isMale = true, language = lang, fatherGiven = "Kaelen" };
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(russian, new List<string> { "given", "patronymic", "family" }, new List<string> { "Vaelic", "Kaelen", "Velsor" }, ctx));

            var wrongFather = new NameGrammarContext { isMale = true, language = lang, fatherGiven = "Thorwin" };
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(russian, new List<string> { "given", "patronymic", "family" }, new List<string> { "Vaelic", "Kaelen", "Velsor" }, wrongFather), "父名槽必须等于父亲的名");

            var noFather = new NameGrammarContext { isMale = true, language = lang };
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(russian, new List<string> { "given", "patronymic", "family" }, new List<string> { "Vaelic", "Kaelen", "Velsor" }, noFather), "无父名上下文时父名槽非法");
        }

        [Test]
        public void SpanishTwoFamilySlots_BothParentsMustMatch()
        {
            LanguageDef lang = LoadLaethis();
            NameFormatDef spanish = new NameFormatDef
            {
                formatId = "test.person.spanish",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "any",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "kin:father.family", separator = " " },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "kin:mother.family", separator = " " },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(spanish, lang));
            var ctx = new NameGrammarContext { isMale = false, language = lang, fatherFamily = "Velsor", motherFamily = "Kaerth" };
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(spanish, new List<string> { "given", "family", "family" }, new List<string> { "Adreia", "Velsor", "Kaerth" }, ctx));
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(spanish, new List<string> { "given", "family", "family" }, new List<string> { "Adreia", "Velsor", "Velsor" }, ctx), "母姓不得写错");
        }

        [Test]
        public void ArabicNasabChain_AllowsBoundedRepetition()
        {
            LanguageDef lang = LoadLaethis();
            NameFormatDef arabic = new NameFormatDef
            {
                formatId = "test.person.arabic",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "any",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", separator = " ", maxCount = 2 },
                },
            };
            Assert.IsTrue(NameGrammar.StructureMatches(arabic, new List<string> { "given", "patronymic" }));
            Assert.IsTrue(NameGrammar.StructureMatches(arabic, new List<string> { "given", "patronymic", "patronymic" }));
            Assert.IsFalse(NameGrammar.StructureMatches(arabic, new List<string> { "given", "patronymic", "patronymic", "patronymic" }), "nasab 链超过 maxCount 应拒绝");
        }

        [Test]
        public void ChineseStyle_TabooCharactersAndSiblingDuplicationRejected()
        {
            var lang = new LanguageDef
            {
                languageId = "test_zh",
                maleNames = new List<string> { "泽东", "建国" },
                femaleNames = new List<string> { "秀兰" },
                familyNames = new List<string> { "毛" },
            };
            NameFormatDef chinese = new NameFormatDef
            {
                formatId = "test.person.chinese",
                languageId = "test_zh",
                scope = NamingScopes.Person,
                gender = "any",
                separator = "",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(chinese, lang));
            var ctx = new NameGrammarContext { isMale = true, language = lang, tabooCharacters = "泽" };
            Assert.AreEqual("毛泽东", NameGrammar.Compose(chinese, new List<string> { "毛", "泽东" }));
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(chinese, new List<string> { "family", "given" }, new List<string> { "毛", "泽东" }, ctx), "避讳字应被拒绝");
            ctx.tabooCharacters = string.Empty;
            ctx.siblingGivenNames.Add("建国");
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(chinese, new List<string> { "family", "given" }, new List<string> { "毛", "泽东" }, ctx));
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(chinese, new List<string> { "family", "given" }, new List<string> { "毛", "建国" }, ctx), "与同辈同名应被拒绝");
        }

        [Test]
        public void LexiconSource_MustStayInsideNamingSpace()
        {
            LanguageDef lang = LoadLaethis();
            string error;
            Assert.IsTrue(NameGrammar.ValidateSource("lexicon:economy.metal.gold", lang, out error), "有锚点且声明 nameScopes 的概念可入名：" + error);
            Assert.IsFalse(NameGrammar.ValidateSource("lexicon:quality.great", lang, out error), "未进入命名空间的概念词形不得用于取名");
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void FormatValidation_RejectsMalformedDefinitions()
        {
            LanguageDef lang = LoadLaethis();
            var missingGiven = new NameFormatDef
            {
                formatId = "test.bad",
                scope = NamingScopes.Person,
                slots = new List<NameSlotDef> { new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family" } },
            };
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(missingGiven, lang), "人名格式缺 given 槽应被拒绝");

            var badSource = new NameFormatDef
            {
                formatId = "test.bad2",
                scope = "constellation",
                slots = new List<NameSlotDef> { new NameSlotDef { role = NameSlotRoles.Given, source = "myth:zeus" } },
            };
            List<string> errors = NameGrammar.ValidateFormat(badSource, lang);
            Assert.GreaterOrEqual(errors.Count, 2, "未知域 + 未知 source 类型都应报错");
        }
    }
}