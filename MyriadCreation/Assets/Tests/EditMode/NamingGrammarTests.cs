using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using MyriadCreation.Content.Modding;
using MyriadCreation.Simulation.Generation;
using MyriadCreation.Simulation.State;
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
            LanguageEngine.Reset();
            SemanticConceptCatalog.Reset();
            NameFormatArchetypeCatalog.Reset();
        }

        private static LanguageDef LoadLaethis()
        {
            SemanticConceptCatalog.Initialize(StreamingRoot);
            NameFormatArchetypeCatalog.Initialize(StreamingRoot);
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
            Assert.AreEqual(4, lang.nameFormats.Count, "Laethis 应有 2 个人名格式 + 聚落格式 + 物产格式");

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

        [Test]
        public void GenerateParts_ExposesSlotsConsistentWithGenerate()
        {
            LanguageDef lang = LoadLaethis();
            NameFormatDef male = PersonNaming.FindPrimaryFormat(lang, true);
            Assert.IsNotNull(male);
            Assert.AreEqual("laethis.person.male", male.formatId);
            var ctx = new NameGrammarContext { isMale = true, language = lang };
            NameGrammarResult parts = NameGrammar.GenerateParts(male, ctx, new Random(12345));
            CollectionAssert.IsEmpty(parts.errors);
            CollectionAssert.AreEqual(new List<string> { "given", "family" }, parts.roles);
            Assert.Contains(parts.GetValue("given"), lang.maleNames, "given 槽应来自男名词池");
            Assert.Contains(parts.GetValue("family"), lang.familyNames, "family 槽应来自姓氏词池");
            Assert.AreEqual(NameGrammar.Generate(male, ctx, new Random(12345), out var errors), parts.display, "Generate 应是 GenerateParts 的字符串投影");
            CollectionAssert.IsEmpty(errors);
            Assert.AreEqual("", parts.GetValue("patronymic"), "没有的槽位返回空串");
        }

        [Test]
        public void PersonNaming_GeneratesByGenderAndFamily_AndIsDeterministic()
        {
            LanguageDef lang = LoadLaethis();
            Assert.IsTrue(PersonNaming.HasPersonFormat(lang));
            for (int entityId = 1; entityId <= 20; entityId++)
            {
                string male = PersonNaming.GenerateNamePart(lang, 0, 20261226, 7, entityId);
                string female = PersonNaming.GenerateNamePart(lang, 1, 20261226, 7, entityId);
                string family = PersonNaming.GenerateNamePart(lang, 2, 20261226, 7, entityId);
                Assert.Contains(male, lang.maleNames, "type 0 应取男名");
                Assert.Contains(female, lang.femaleNames, "type 1 应取女名");
                Assert.Contains(family, lang.familyNames, "type 2 应取姓氏");
                Assert.AreEqual(male, PersonNaming.GenerateNamePart(lang, 0, 20261226, 7, entityId), "同种子同日子同 id 必得同名");
            }
            var distinct = new HashSet<string>();
            for (int entityId = 1; entityId <= 30; entityId++)
            {
                distinct.Add(PersonNaming.GenerateNamePart(lang, 0, 99, 1, entityId));
            }
            Assert.Greater(distinct.Count, 1, "不同角色 id 不应千人一面");
            Assert.GreaterOrEqual(distinct.Count, 8, "30 个角色至少应出现 8 个不同男名");

            Assert.IsFalse(PersonNaming.HasPersonFormat(null));
            Assert.AreEqual("", PersonNaming.GenerateNamePart(new LanguageDef { languageId = "no_format" }, 0, 1, 1, 1), "无格式语言应返回空串交回旧词池");
        }

        [Test]
        public void PersonNaming_RequiresFather_WhenPrimaryFormatHasPatronymic()
        {
            var lang = new LanguageDef
            {
                languageId = "test_ru",
                maleNames = new List<string> { "Ivan" },
                familyNames = new List<string> { "Petrov" },
            };
            lang.nameFormats.Add(new NameFormatDef
            {
                formatId = "test.ru.male",
                languageId = "test_ru",
                scope = NamingScopes.Person,
                gender = "male",
                primary = true,
                separator = " ",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "", gender = "male" },
                    new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", separator = " " },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
                },
            });
            Assert.AreEqual("", PersonNaming.GenerateNamePart(lang, 0, 1, 1, 1), "缺父名时父称格式不得硬造");
            Assert.IsTrue(PersonNaming.TryGenerate(lang, true, new NameGrammarContext { fatherGiven = "Anton" }, new Random(3), out string given, out string family, out var errors), string.Join(";", errors));
            Assert.AreEqual("Ivan", given);
            Assert.AreEqual("Petrov", family);
        }

        [Test]
        public void PlaceNameGenerator_UsesLexiconTerrainWords_AndComposesSettlementNames()
        {
            LanguageDef lang = LoadLaethis();
            Assert.AreEqual("Vael", PlaceNameGenerator.FindTerrainWord(lang, "valley"), "目录已载入时地貌词应取词库词形");
            Assert.AreEqual("Karn", PlaceNameGenerator.FindTerrainWord(lang, "mountain"));
            Assert.AreEqual("Laemor", PlaceNameGenerator.Generate("river", "city", lang), "Generate 也应优先词库");

            string cityA = PlaceNameGenerator.GenerateFromLanguage(lang, "city", new Random(7));
            string cityB = PlaceNameGenerator.GenerateFromLanguage(lang, "city", new Random(7));
            Assert.AreEqual(cityA, cityB, "同种子同结果");
            Assert.IsTrue(cityA.EndsWith("hold"), "城市后缀应为 hold：" + cityA);
            Assert.Greater(cityA.Length, "hold".Length);

            string home = PlaceNameGenerator.GenerateFromLanguage(lang, "home", new Random(11));
            Assert.IsTrue(home.EndsWith("stead"), "聚落后缀应为 stead：" + home);

            for (int seed = 0; seed < 40; seed++)
            {
                string port = PlaceNameGenerator.GenerateFromLanguage(lang, "port", new Random(seed));
                Assert.IsTrue(port == "Mereport" || port == "Laemorport", "港口只能由水缘地貌词干构成：" + port);
                Assert.IsFalse(PlaceNameGenerator.GenerateFromLanguage(lang, "city", new Random(seed)).StartsWith("Thal"), "sea 未声明 settlement 命名域，不得作聚落词干");
            }

            int plain = 0;
            int desert = 0;
            for (int seed = 0; seed < 600; seed++)
            {
                string name = PlaceNameGenerator.GenerateFromLanguage(lang, "city", new Random(seed));
                if (name.StartsWith("Leth"))
                {
                    plain++;
                }
                else if (name.StartsWith("Sahr"))
                {
                    desert++;
                }
            }
            Assert.Greater(plain, desert, "nameWeight 应生效：plain(6) 应比 desert(2) 更常见");
            Assert.Greater(plain + desert, 0);
        }

        [Test]
        public void CompoundSource_JoinsSegmentsAndValidatesDecomposition()
        {
            LanguageDef lang = LoadLaethis();
            string error;
            Assert.IsTrue(NameGrammar.ValidateSource("compound:lexicon:quality.glory+title:title_king", lang, out error), error);
            Assert.IsFalse(NameGrammar.ValidateSource("compound:lexicon:quality.glory", lang, out error), "单段 compound 应被拒");
            Assert.IsFalse(NameGrammar.ValidateSource("compound:lexicon:quality.glory+lexicon:quality.fate", lang, out error), "未进命名空间的语素应被拒");
            Assert.IsFalse(NameGrammar.ValidateSource("compound:compound:lexicon:quality.glory+title:title_king", lang, out error), "嵌套 compound 应被拒");
            Assert.IsFalse(NameGrammar.ValidateSource("lexicon:society.roles.king", lang, out error), "D206：头衔归 Titles.json/语言 titleForms，king 不再作命名空间概念");
            Assert.IsFalse(NameGrammar.ValidateSource("title:title_duke", lang, out error), "语言没有该头衔词形时应被拒");

            var format = new NameFormatDef
            {
                formatId = "test.person.compound",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "any",
                separator = " ",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "compound:lexicon:quality.glory+title:title_king", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(format, lang));
            var ctx = new NameGrammarContext { isMale = true, language = lang, selfFamily = "Velsor" };
            NameGrammarResult result = NameGrammar.GenerateParts(format, ctx, new Random(7));
            CollectionAssert.IsEmpty(result.errors);
            Assert.AreEqual("GlorRik", result.GetValue(NameSlotRoles.Given), "两段词形应直接相接");
            Assert.AreEqual("GlorRik Velsor", result.display);
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(format, new List<string> { "given", "family" }, new List<string> { "GlorRik", "Velsor" }, ctx));
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(format, new List<string> { "given", "family" }, new List<string> { "RikGlor", "Velsor" }, ctx), "语素顺序颠倒应被拒");
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(format, new List<string> { "given", "family" }, new List<string> { "Glor", "Velsor" }, ctx), "只取半段词形应被拒");
        }

        [Test]
        public void TypologySamples_CoverAncientAndModernNameStructures()
        {
            LoadLaethis(); // 载入语义概念目录，纳入命名空间的概念才可作语素

            // 阿卡德/巴比伦：神名+祈愿动词的句子式名（Nabû-iddin）
            var akkadianLang = new LanguageDef { languageId = "test_akkadian" };
            akkadianLang.lexicon.Add(new LexemeDef("society.belief.divine", "Nab", "noun"));
            akkadianLang.lexicon.Add(new LexemeDef("action.give", "iddin", "noun"));
            var akkadian = new NameFormatDef
            {
                formatId = "test.akkadian",
                languageId = akkadianLang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "compound:lexicon:society.belief.divine+lexicon:action.give", separator = "" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(akkadian, akkadianLang));
            var akkadianCtx = new NameGrammarContext { isMale = true, language = akkadianLang };
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(akkadian, new List<string> { "given" }, new List<string> { "Nabiddin" }, akkadianCtx));
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(akkadian, new List<string> { "given" }, new List<string> { "Nabid" }, akkadianCtx), "缺一段语素应被拒");
            Assert.AreEqual("Nabiddin", NameGrammar.Generate(akkadian, akkadianCtx, new Random(3), out var akkadianErrors));
            CollectionAssert.IsEmpty(akkadianErrors);

            // 日耳曼：双词干名（Æþel-ræd）；凯尔特：战+王（Cingeto-rix）
            var germanicLang = new LanguageDef { languageId = "test_germanic" };
            germanicLang.lexicon.Add(new LexemeDef("quality.great", "Æþel", "adj"));
            germanicLang.lexicon.Add(new LexemeDef("quality.wisdom", "ræd", "noun"));
            var germanic = new NameFormatDef
            {
                formatId = "test.germanic",
                languageId = germanicLang.languageId,
                scope = NamingScopes.Person,
                gender = "any",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "compound:lexicon:quality.great+lexicon:quality.wisdom", separator = "" },
                },
            };
            var germanicCtx = new NameGrammarContext { isMale = true, language = germanicLang };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(germanic, germanicLang));
            Assert.AreEqual("Æþelræd", NameGrammar.Generate(germanic, germanicCtx, new Random(1), out var germanicErrors));
            CollectionAssert.IsEmpty(germanicErrors);

            // 希伯来：神名+动词 + ben 父名
            var hebrewLang = new LanguageDef { languageId = "test_hebrew" };
            hebrewLang.lexicon.Add(new LexemeDef("society.belief.divine", "Yeho", "noun"));
            hebrewLang.lexicon.Add(new LexemeDef("action.give", "natan", "noun"));
            var hebrew = new NameFormatDef
            {
                formatId = "test.hebrew",
                languageId = hebrewLang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "compound:lexicon:society.belief.divine+lexicon:action.give", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", separator = " ben " },
                },
            };
            var hebrewCtx = new NameGrammarContext { isMale = true, language = hebrewLang, fatherGiven = "David" };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(hebrew, hebrewLang));
            Assert.AreEqual("Yehonatan ben David", NameGrammar.Generate(hebrew, hebrewCtx, new Random(1), out var hebrewErrors));
            CollectionAssert.IsEmpty(hebrewErrors);

            // 汉语：姓 + 行辈字 + 复合名；避讳同时约束行辈字
            var chineseLang = new LanguageDef { languageId = "test_chinese_d205" };
            chineseLang.familyNames.Add("王");
            chineseLang.femaleNames.Add("秀兰");
            chineseLang.lexicon.Add(new LexemeDef("quality.patience", "仁", "noun"));
            chineseLang.lexicon.Add(new LexemeDef("quality.wisdom", "智", "noun"));
            chineseLang.lexicon.Add(new LexemeDef("quality.courage", "勇", "noun"));
            var chinese = new NameFormatDef
            {
                formatId = "test.chinese.generation",
                languageId = chineseLang.languageId,
                scope = NamingScopes.Person,
                gender = "any",
                separator = "",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Generation, source = "lexicon:quality.patience", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Given, source = "compound:lexicon:quality.wisdom+lexicon:quality.courage", separator = "" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(chinese, chineseLang));
            var chineseCtx = new NameGrammarContext { isMale = true, language = chineseLang };
            Assert.AreEqual("王仁智勇", NameGrammar.Generate(chinese, chineseCtx, new Random(1), out var chineseErrors));
            CollectionAssert.IsEmpty(chineseErrors);
            var tabooCtx = new NameGrammarContext { isMale = true, language = chineseLang, tabooCharacters = "仁" };
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(chinese, new List<string> { "family", "generation", "given" }, new List<string> { "王", "仁", "智勇" }, tabooCtx), "避讳字不得出现在行辈字上");

            // 纳瓦特尔/玛雅：历法日符单名（mononym）
            var nahuatlLang = new LanguageDef { languageId = "test_nahuatl" };
            nahuatlLang.lexicon.Add(new LexemeDef("nature.animal.wolf", "Cuetlachtli", "noun"));
            var nahuatl = new NameFormatDef
            {
                formatId = "test.nahuatl",
                languageId = nahuatlLang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "lexicon:nature.animal.wolf", separator = "" },
                },
            };
            var nahuatlCtx = new NameGrammarContext { isMale = true, language = nahuatlLang };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(nahuatl, nahuatlLang));
            Assert.AreEqual("Cuetlachtli", NameGrammar.Generate(nahuatl, nahuatlCtx, new Random(1), out var nahuatlErrors));
            CollectionAssert.IsEmpty(nahuatlErrors);
        }

        [Test]
        public void SuffixSource_AppendsDerivationAndValidatesBase()
        {
            LoadLaethis();
            // 俄语父称：名 + 父名派生（-ovich/-ovna）+ 姓
            var russianLang = new LanguageDef { languageId = "test_russian_d206" };
            russianLang.maleNames.Add("Ivan");
            russianLang.femaleNames.Add("Olga");
            var russianMale = new NameFormatDef
            {
                formatId = "test.russian.male",
                languageId = russianLang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "", gender = "male" },
                    new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", separator = " ", suffix = "ovich" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(russianMale, russianLang));
            var russianCtx = new NameGrammarContext { isMale = true, language = russianLang, fatherGiven = "Anton" };
            Assert.AreEqual("Ivan Antonovich", NameGrammar.Generate(russianMale, russianCtx, new Random(1), out var russianErrors));
            CollectionAssert.IsEmpty(russianErrors);
            NameGrammarResult russianParts = NameGrammar.GenerateParts(russianMale, russianCtx, new Random(1));
            Assert.AreEqual("Antonovich", russianParts.GetValue(NameSlotRoles.Patronymic), "后缀随槽位取值一起保存与显示");
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(russianMale, new List<string> { "given", "patronymic" }, new List<string> { "Ivan", "Antonovich" }, russianCtx));
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(russianMale, new List<string> { "given", "patronymic" }, new List<string> { "Ivan", "Anton" }, russianCtx), "缺后缀应被拒");
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(russianMale, new List<string> { "given", "patronymic" }, new List<string> { "Ivan", "Borisovich" }, russianCtx), "后缀对但基名不是真父名应被拒");
            var femaleCtx = new NameGrammarContext { isMale = false, language = russianLang, fatherGiven = "Anton" };
            var russianFemale = new NameFormatDef
            {
                formatId = "test.russian.female",
                languageId = russianLang.languageId,
                scope = NamingScopes.Person,
                gender = "female",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "", gender = "female" },
                    new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", separator = " ", suffix = "ovna" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(russianFemale, russianLang));
            Assert.AreEqual("Olga Antonovna", NameGrammar.Generate(russianFemale, femaleCtx, new Random(1), out var femaleErrors));
            CollectionAssert.IsEmpty(femaleErrors);

            // 后缀接到词库词形上（Laethis：great=Mor + ric）；后缀过长/含空白在格式校验期被拒
            var laethis = LoadLaethis();
            var suffixed = new NameFormatDef
            {
                formatId = "test.laethis.suffixed",
                languageId = laethis.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "lexicon:quality.great", separator = "", suffix = "ric" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(suffixed, laethis));
            var laethisCtx = new NameGrammarContext { isMale = true, language = laethis };
            Assert.AreEqual("Morric", NameGrammar.Generate(suffixed, laethisCtx, new Random(1), out var suffixErrors));
            CollectionAssert.IsEmpty(suffixErrors);
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(suffixed, new List<string> { "given" }, new List<string> { "Mor" }, laethisCtx));
            var badSuffix = new NameFormatDef
            {
                formatId = "test.bad.suffix",
                languageId = laethis.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "lexicon:quality.great", separator = "", suffix = "abcdefghijklm" },
                },
            };
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(badSuffix, laethis), "后缀过长应被拒");
            badSuffix.slots[0].suffix = " ric";
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(badSuffix, laethis), "后缀含空白应被拒");
        }

        [Test]
        public void TitleSource_UsesLanguageTitleFormsAsNameElement()
        {
            LanguageDef lang = LoadLaethis();
            Assert.AreEqual("Rik", TitleNaming.FindTitleWord(lang, "title_king"), "Laethis 的 title_king 词形应来自 Language.json 的 titleForms");
            Assert.AreEqual(string.Empty, TitleNaming.FindTitleWord(lang, "title_duke"), "未声明词形的头衔返回空串");
            string error;
            Assert.IsTrue(NameGrammar.ValidateSource("title:title_king", lang, out error), error);
            var format = new NameFormatDef
            {
                formatId = "test.person.title_given",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "title:title_king", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(format, lang));
            var ctx = new NameGrammarContext { isMale = true, language = lang, selfFamily = "Velsor" };
            Assert.AreEqual("Rik Velsor", NameGrammar.Generate(format, ctx, new Random(1), out var errors), "头衔词形可作名字语素");
            CollectionAssert.IsEmpty(errors);
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(format, new List<string> { "given", "family" }, new List<string> { "Rik", "Velsor" }, ctx));
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(format, new List<string> { "given", "family" }, new List<string> { "Rex", "Velsor" }, ctx), "非该语言头衔词形应被拒");
        }

        [Test]
        public void TitleNaming_ComposesRulerTitleFromLanguageForms()
        {
            LanguageDef lang = LoadLaethis();
            Assert.AreEqual("Rik 拉希斯人", TitleNaming.ComposeRulerTitle("拉希斯人", "title_king", "王", lang), "语言有词形与 titlePattern 时用语言词形");
            Assert.AreEqual("拉希斯人之王", TitleNaming.ComposeRulerTitle("拉希斯人", "title_king", "王", null), "无语言时退回通用称谓词与「之」模式");
            var rexLang = new LanguageDef { languageId = "test_rex" };
            rexLang.titleForms.Add(new TitleFormDef { titleId = "title_king", word = "Rex" });
            Assert.AreEqual("拉希斯人 Rex", TitleNaming.ComposeRulerTitle("拉希斯人", "title_king", "王", rexLang), "有词形无模式时退回「基名 头衔」");
            rexLang.titlePattern = "{title} of {base}";
            Assert.AreEqual("Rex of 拉希斯人", TitleNaming.ComposeRulerTitle("拉希斯人", "title_king", "王", rexLang));
            var bareLang = new LanguageDef { languageId = "test_bare", titlePattern = "{base}·{title}" };
            Assert.AreEqual("拉希斯人·王", TitleNaming.ComposeRulerTitle("拉希斯人", "title_king", "王", bareLang), "无词形时仍用通用称谓词");
        }

        [Test]
        public void FormatArchetypes_MatchLaethisFormatsAndRejectMismatches()
        {
            LanguageDef lang = LoadLaethis();
            Assert.IsTrue(NameFormatArchetypeCatalog.IsLoaded, "格式原型目录应随内容加载");
            Assert.AreEqual(14, NameFormatArchetypeCatalog.Count, "格式原型库应有 14 条抽象原型（D208 起按结构命名、面向普适）");
            Assert.IsTrue(NameFormatArchetypeCatalog.Contains("person.given_family"), "应含「本名+家姓式」原型");
            Assert.IsTrue(NameFormatArchetypeCatalog.Contains("person.theophoric"), "应含「神名祈愿式」原型");
            Assert.IsTrue(NameFormatArchetypeCatalog.Contains("person.given_matronymic") && NameFormatArchetypeCatalog.Contains("person.given_double_family")
                && NameFormatArchetypeCatalog.Contains("person.given_lineage_nisba") && NameFormatArchetypeCatalog.Contains("person.family_generation_given"), "应含母名式/双家姓式/世系籍贯式/行辈谱名式等通用原型");
            Assert.IsFalse(NameFormatArchetypeCatalog.Contains("person.dithematic") || NameFormatArchetypeCatalog.Contains("person.nasab_nisba")
                || NameFormatArchetypeCatalog.Contains("person.family_compound_given") || NameFormatArchetypeCatalog.Contains("person.given_family_two"), "不应保留以单一文明命名的旧原型 id");

            // Laethis 的两个主格式标注了 person.given_family 且与原型一致
            foreach (NameFormatDef format in lang.nameFormats)
            {
                Assert.AreEqual("person.given_family", format.archetypeId, format.formatId + " 应标注格式原型");
                Assert.IsTrue(NameFormatArchetypeCatalog.Matches(format.archetypeId, format), format.formatId + " 应符合所标原型");
                CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(format, lang), format.formatId + " 应通过含原型核对的格式校验");
            }

            // 负例 1：槽位顺序与原型不符（家姓在前却标「本名+家姓式」）
            var swapped = new NameFormatDef
            {
                formatId = "test.swapped",
                archetypeId = "person.given_family",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                },
            };
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(swapped, lang), "槽位顺序不符原型的格式应被拒");
            Assert.IsTrue(NameFormatArchetypeCatalog.Matches("person.family_given", swapped), "同一格式应落在「姓前式」原型上");

            // 负例 2：未知原型 id
            var unknown = new NameFormatDef
            {
                formatId = "test.unknown_archetype",
                archetypeId = "person.nonesuch",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
                },
            };
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(unknown, lang), "未知原型 id 应被拒");

            // 负例 3：神名祈愿式要求含 society.belief.divine；双词干式反而禁止神名语素
            var noDivine = new NameFormatDef
            {
                formatId = "test.no_divine",
                archetypeId = "person.theophoric",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "compound:lexicon:quality.great+lexicon:quality.glory", separator = "" },
                },
            };
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(noDivine, lang), "不含神名语素的复合名不得标作神名祈愿式");
            noDivine.archetypeId = "person.compound_given";
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(noDivine, lang), "不含神名语素的复合名应落在双词干式");

            // 负例 4：双词干式不允许派生后缀；单名式允许
            var suffixed = new NameFormatDef
            {
                formatId = "test.compound_given_suffix",
                archetypeId = "person.compound_given",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "compound:lexicon:quality.great+lexicon:quality.glory", separator = "", suffix = "ric" },
                },
            };
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(suffixed, lang), "复合本名式原型不允许派生后缀");
            var mononym = new NameFormatDef
            {
                formatId = "test.mononym",
                archetypeId = "person.mononym",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "lexicon:nature.landform.valley", separator = "", suffix = "ric" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(mononym, lang), "单名式允许语义词位与派生后缀");

            // 负例 5（D208 普适性）：复合本名 + 家姓 与 姓 + 复合本名 都应收进「本名+家姓式 / 家姓前置式」，
            // 而不是各自绑死某个文明的专用原型；带母名的格式应落在母名式。
            var compoundAndFamily = new NameFormatDef
            {
                formatId = "test.compound_family",
                archetypeId = "person.given_family",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "compound:lexicon:quality.great+lexicon:quality.glory", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "kin:father.family", separator = " " },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(compoundAndFamily, lang), "复合本名+家姓应落入通用的本名+家姓式");
            var matronymic = new NameFormatDef
            {
                formatId = "test.matronymic",
                archetypeId = "person.given_matronymic",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Matronymic, source = "kin:mother.given", separator = " ", suffix = "arson" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(matronymic, lang), "本名+母名(+后缀)应落入母名式");
        }

        [Test]
        public void ReligionContext_GatesOfficeAndNatureTheophoricMorphemes()
        {
            LanguageDef lang = LoadLaethis();
            string error;
            Assert.IsTrue(NameGrammar.ValidateSource("compound:office:society.belief.office.cosmic.creator+lexicon:quality.glory", lang, out error),
                "D209：神职叶子 + 可命名语素应可组成复合来源：" + error);
            Assert.IsTrue(NameGrammar.ValidateSource("compound:nature:society.belief.nature.cosmic.light+lexicon:quality.great", lang, out error),
                "D209：神格叶子 + 可命名语素应可组成复合来源：" + error);
            Assert.IsFalse(NameGrammar.ValidateSource("office:society.belief.office.cosmic.creator", lang, out error),
                "D209：office: 不允许脱离 compound 单独作槽位来源");
            Assert.IsFalse(NameGrammar.ValidateSource("compound:office:society.belief.office.cosmic+lexicon:quality.glory", lang, out error),
                "D209：分类节点不能作神职语素");
            Assert.IsFalse(SemanticConceptCatalog.IsNameable("society.belief.office.cosmic.creator")
                && SemanticConceptCatalog.IsNameable("society.belief.nature.cosmic.light"),
                "D209：神职/神格仍不进入语义命名空间");

            var officeFormat = new NameFormatDef
            {
                formatId = "test.d209.office",
                archetypeId = "person.theophoric",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "compound:office:society.belief.office.cosmic.creator+lexicon:quality.glory", separator = "" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(officeFormat, lang), "D209：带神职语素的复合名应符合神名祈愿式原型");
            officeFormat.archetypeId = "person.compound_given";
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(officeFormat, lang), "D209：双词干式仍禁止神性语素（含 office:）");
            officeFormat.archetypeId = "person.theophoric";

            var ctx = new NameGrammarContext { isMale = true, language = lang };
            PersonNaming.ApplyFaithContext(ctx, 100, "society.belief.office.cosmic.creator", "society.belief.nature.cosmic.light", "");
            Assert.AreEqual(100, ctx.religionId);
            Assert.AreEqual("AelGlor", NameGrammar.Generate(officeFormat, ctx, new Random(1), out var errors), "D209：主神神职契合时应生成神名式：" + string.Join(";", errors));
            CollectionAssert.IsEmpty(errors);
            string noContextName = NameGrammar.Generate(officeFormat, new NameGrammarContext { isMale = true, language = lang }, new Random(1), out var noContextErrors);
            Assert.AreEqual(string.Empty, noContextName, "D209：没有宗教上下文时不得凭空生成神名");
            Assert.IsNotEmpty(noContextErrors);
            var wrongCtx = new NameGrammarContext
            {
                isMale = true, language = lang,
                primaryOfficeConceptId = "society.belief.office.warfare.war_god",
                primaryNatureConceptId = "society.belief.nature.cosmic.light",
            };
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(officeFormat, new List<string> { "given" }, new List<string> { "AelGlor" }, wrongCtx),
                "D209：宗教上下文神职不同则应拒绝该神名");
        }

        [Test]
        public void DerivedNameSlots_SupportRootAndTruncate_FromLexiconAlternateForms()
        {
            var lang = new LanguageDef { languageId = "d210_ru" };
            lang.maleNames.Add("Иван");
            lang.femaleNames.Add("Ольга");
            lang.familyNames.Add("Петров");
            lang.lexicon.Add(new LexemeDef("action.guard", "Александр", "noun", new List<string> { "Саша", "Шура" }));
            lang.lexicon.Add(new LexemeDef("quality.protection", "Jón", "noun", new List<string> { "Jóns" }));

            // D210 1：俄语式昵称——truncate 取 alternateForms（Саша 型），不硬编码任何昵称表。
            var nickname = new NameFormatDef
            {
                formatId = "test.d210.nickname",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                primary = true,
                separator = " ",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "lexicon:action.guard", derivation = NameDerivations.Truncate, separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = " " },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(nickname, lang), "D210：truncate 派生格式应合法");
            var nickCtx = new NameGrammarContext { isMale = true, language = lang, selfFamily = "Петров" };
            string nick = NameGrammar.Generate(nickname, nickCtx, new Random(1), out var nickErrors);
            CollectionAssert.IsEmpty(nickErrors);
            string nickGiven = nick.Split(' ')[0];
            Assert.IsTrue(nickGiven == "Саша" || nickGiven == "Шура", "D210：truncate 应取词位替代形，实得 " + nick);
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(nickname, new List<string> { "given", "family" }, new List<string> { nickGiven, "Петров" }, nickCtx),
                "D210：替代形应通过校验");
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(nickname, new List<string> { "given", "family" }, new List<string> { "Александр", "Петров" }, nickCtx),
                "D210：truncate 槽位不接受词库基形");

            // D210 2：冰岛属格基形——父亲名 Jón 的属格替代形 Jóns + son → Jónsson。
            var icelandic = new NameFormatDef
            {
                formatId = "test.d210.icelandic",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                primary = true,
                separator = " ",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", derivation = NameDerivations.Truncate, suffix = "son", separator = " " },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(icelandic, lang), "D210：属格替代形 + 后缀格式应合法");
            var iceCtx = new NameGrammarContext { isMale = true, language = lang, fatherGiven = "Jón" };
            Assert.AreEqual("Иван Jónsson", NameGrammar.Generate(icelandic, iceCtx, new Random(3), out var iceErrors), "D210：Jón→Jóns+sson");
            CollectionAssert.IsEmpty(iceErrors);
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(icelandic, new List<string> { "given", "patronymic" }, new List<string> { "Иван", "Jónsson" }, iceCtx), "D210：Jónsson 应通过");
            Assert.IsNotEmpty(NameGrammar.ValidatePersonName(icelandic, new List<string> { "given", "patronymic" }, new List<string> { "Иван", "Jónsson" }, new NameGrammarContext { isMale = true, language = lang, fatherGiven = "Erik" }),
                "D210：父名不符时应拒绝 Jónsson");

            // D210 3：root 去词尾变格——把属格形 Jóns 还原为词库基形 Jón。
            var rootFormat = new NameFormatDef
            {
                formatId = "test.d210.root",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "any",
                primary = true,
                separator = "",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "kin:father.given", derivation = NameDerivations.Root, separator = "" },
                },
            };
            CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(rootFormat, lang), "D210：root 派生格式应合法");
            var rootCtx = new NameGrammarContext { isMale = true, language = lang, fatherGiven = "Jóns" };
            Assert.AreEqual("Jón", NameGrammar.Generate(rootFormat, rootCtx, new Random(1), out var rootErrors), "D210：root 应还原词库基形");
            CollectionAssert.IsEmpty(rootErrors);
            CollectionAssert.IsEmpty(NameGrammar.ValidatePersonName(rootFormat, new List<string> { "given" }, new List<string> { "Jón" }, rootCtx), "D210：还原后的基形应通过");

            // D210 4：边界——未知派生方式、suffix 缺后缀、compound 不可用 root/truncate、无替代形生成失败。
            var badDerivation = new NameFormatDef
            {
                formatId = "test.d210.bad", languageId = lang.languageId, scope = NamingScopes.Person, gender = "any",
                slots = new List<NameSlotDef> { new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", derivation = "magic" } },
            };
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(badDerivation, lang), "D210：未知 derivation 应被拒");
            var suffixMissing = new NameFormatDef
            {
                formatId = "test.d210.suffix", languageId = lang.languageId, scope = NamingScopes.Person, gender = "any",
                slots = new List<NameSlotDef> { new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", derivation = NameDerivations.Suffix } },
            };
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(suffixMissing, lang), "D210：suffix 派生缺后缀应被拒");
            var compoundDerived = new NameFormatDef
            {
                formatId = "test.d210.compound", languageId = lang.languageId, scope = NamingScopes.Person, gender = "any",
                slots = new List<NameSlotDef> { new NameSlotDef { role = NameSlotRoles.Given, source = "compound:lexicon:quality.protection+lexicon:action.guard", derivation = NameDerivations.Truncate } },
            };
            Assert.IsNotEmpty(NameGrammar.ValidateFormat(compoundDerived, lang), "D210：compound 整体不接受 root/truncate");
            lang.lexicon.Add(new LexemeDef("quality.glory", "Glor", "noun"));
            var noAlt = new NameFormatDef
            {
                formatId = "test.d210.noalt", languageId = lang.languageId, scope = NamingScopes.Person, gender = "any",
                slots = new List<NameSlotDef> { new NameSlotDef { role = NameSlotRoles.Given, source = "lexicon:quality.glory", derivation = NameDerivations.Truncate } },
            };
            NameGrammar.Generate(noAlt, new NameGrammarContext { isMale = true, language = lang }, new Random(1), out var noAltErrors);
            Assert.IsNotEmpty(noAltErrors, "D210：词位没有 alternateForms 时 truncate 应失败而非硬切");
        }

        [Test]
        public void FamilyContext_FeedsPatronymic_AndSiblingNamesAreAvoided()
        {
            var ctx = new NameGrammarContext();
            PersonNaming.ApplyFamilyContext(ctx, "Anton", "Olga", "Petrov", "Petrova", "Petrov", new[] { "Ivan", "", "Ivan", "Boris" });
            Assert.AreEqual("Anton", ctx.fatherGiven);
            Assert.AreEqual("Olga", ctx.motherGiven);
            Assert.AreEqual("Petrov", ctx.fatherFamily);
            Assert.AreEqual("Petrova", ctx.motherFamily);
            Assert.AreEqual("Petrov", ctx.selfFamily);
            CollectionAssert.AreEqual(new[] { "Ivan", "Boris" }, ctx.siblingGivenNames, "D210：同辈名去重且跳过空串");

            var lang = new LanguageDef { languageId = "d210_family" };
            lang.maleNames.Add("Ivan");
            lang.femaleNames.Add("Olga");
            lang.familyNames.Add("Petrov");
            lang.lexicon.Add(new LexemeDef("quality.protection", "Jón", "noun", new List<string> { "Jóns" }));
            var format = new NameFormatDef
            {
                formatId = "test.d210.family",
                archetypeId = "person.given_patronymic_family",
                languageId = lang.languageId,
                scope = NamingScopes.Person,
                gender = "male",
                primary = true,
                separator = " ",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Patronymic, source = "kin:father.given", suffix = "ovich", derivation = NameDerivations.Suffix, separator = " " },
                    new NameSlotDef { role = NameSlotRoles.Family, source = "kin:father.family", separator = " " },
                },
            };
            lang.nameFormats.Add(format);
            ctx.language = lang;
            ctx.isMale = true;
            ctx.siblingGivenNames.Clear();
            string generated = NameGrammar.Generate(format, ctx, new Random(2), out var errors);
            Assert.AreEqual("Ivan Antonovich Petrov", generated, "D210：真实家庭上下文应喂给父称与家姓：" + string.Join(";", errors));
            CollectionAssert.IsEmpty(errors);

            // 同辈已用名：语言只有 Ivan 一个男名，同辈已有 Ivan 时重复尝试仍应失败，交回调用方。
            var siblingCtx = new NameGrammarContext { isMale = true, language = lang, siblingGivenNames = new List<string> { "Ivan" } };
            Assert.AreEqual(string.Empty, PersonNaming.GenerateNamePart(lang, 0, 7, 1, 5, siblingCtx), "D210：同辈重名应被拒绝并最终返回空");
            Assert.AreEqual("Ivan", PersonNaming.GenerateNamePart(lang, 0, 7, 1, 5, new NameGrammarContext { isMale = true, language = lang }),
                "D210：无同辈重名时同一入口应能正常取名");
        }

        [Test]
        public void DisplayStyle_AndFullName_RespectSurnameFirstLanguages()
        {
            var zh = new LanguageDef { languageId = "d210_zh" };
            zh.maleNames.Add("泽东");
            zh.femaleNames.Add("慧");
            zh.familyNames.Add("毛");
            zh.nameFormats.Add(new NameFormatDef
            {
                formatId = "test.d210.zh", languageId = zh.languageId, scope = NamingScopes.Person, gender = "any", primary = true, separator = "",
                slots = new List<NameSlotDef>
                {
                    new NameSlotDef { role = NameSlotRoles.Family, source = "pool:family", separator = "" },
                    new NameSlotDef { role = NameSlotRoles.Given, source = "pool:given", separator = "" },
                },
            });
            Assert.IsTrue(PersonNaming.GetDisplayStyle(zh, true, out bool familyFirst, out string separator), "D210：汉语式格式应给出显示风格");
            Assert.IsTrue(familyFirst, "D210：family 槽在 given 前应判为姓前式");
            Assert.AreEqual(string.Empty, separator, "D210：汉语式无分隔符");

            var c = new CharacterData { firstName = "泽东", lastName = "毛", nameFamilyFirst = familyFirst, nameDisplaySeparator = separator };
            Assert.AreEqual("毛泽东", c.fullName, "D210：fullName 应按姓前式拼装，不改存储字段");
            Assert.AreEqual("泽东", c.firstName);
            Assert.AreEqual("毛", c.lastName);
            var legacy = new CharacterData { firstName = "John", lastName = "Smith" };
            Assert.AreEqual("John Smith", legacy.fullName, "D210：默认仍保持名 姓 旧式");
        }

        [Test]
        public void GoodsNaming_AllGoodsConcepts_GenerateValidNames_WithOptionalOrigin()
        {
            LanguageDef lang = LoadLaethis();
            int count = 0;
            foreach (SemanticConceptDef def in SemanticConceptCatalog.GetByScope(NamingScopes.Goods))
            {
                string name = GoodsNaming.Generate(lang, def.conceptId, new Random(123), out var errors);
                CollectionAssert.IsEmpty(errors, def.conceptId + " 物产名应合法：" + string.Join("; ", errors));
                Assert.IsFalse(string.IsNullOrEmpty(name), def.conceptId + " 应生成非空物产名");
                string withOrigin = GoodsNaming.Generate(lang, def.conceptId, new Random(123), out errors, "Vaelhold");
                CollectionAssert.IsEmpty(errors, def.conceptId + " 带产地物产名应合法：" + string.Join("; ", errors));
                Assert.AreEqual(name + " Vaelhold", withOrigin, "D211：物产名=词库词形+可选产地");
                count++;
            }
            Assert.AreEqual(53, count, "D211：goods 53 个可命名概念全部可生成物产名");
            Assert.AreEqual(string.Empty, GoodsNaming.Generate(lang, "nature.landform.mountain", new Random(1), out var badErrors),
                "D211：不在 goods 命名空间的概念不能生成物产名");
            Assert.IsNotEmpty(badErrors);
        }

        [Test]
        public void SettlementFormat_GeneratesViaSemanticScopeAndPlaceSuffix()
        {
            LanguageDef lang = LoadLaethis();
            var ctx = new NameGrammarContext { language = lang, placeSuffixSemantic = "home" };
            string first = NameGrammar.Generate(NamingScopes.Settlement, lang, ctx, new Random(2026), out var errors);
            string second = NameGrammar.Generate(NamingScopes.Settlement, lang, ctx, new Random(2026), out errors);
            CollectionAssert.IsEmpty(errors);
            Assert.AreEqual(first, second, "D211：同 seed 聚落名应确定性一致");
            Assert.IsTrue(first.EndsWith("stead"), "D211：聚落名应拼上语境指定的地点后缀词，实际：" + first);
        }

        [Test]
        public void AllTitleForms_CompleteForBaseLanguage()
        {
            SemanticConceptCatalog.Initialize(StreamingRoot);
            NameFormatArchetypeCatalog.Initialize(StreamingRoot);
            var index = new ContentDefinitionIndex();
            index.Initialize(StreamingRoot, ContentDefinitionIndex.InnovationFallbackGroups.Default);
            Assert.AreEqual(1, index.Languages.Count, "D212：基础语言只保留核心设定语言 Laethis，不内置虚构语言包");

            LanguageDef laethis;
            Assert.IsTrue(index.Languages.TryGetValue("laethis_lang", out laethis), "缺少语言包 laethis_lang");
            Assert.AreEqual(15, laethis.titleForms.Count, "D212：Laethis 应补齐全部 15 个头衔词形");
            var titleIds = new HashSet<string>();
            var titleWords = new HashSet<string>();
            foreach (TitleFormDef form in laethis.titleForms)
            {
                Assert.IsFalse(string.IsNullOrEmpty(form.titleId), "头衔 id 不得为空");
                Assert.IsFalse(string.IsNullOrEmpty(form.word), "头衔词形不得为空：" + form.titleId);
                Assert.IsTrue(titleIds.Add(form.titleId), "头衔 id 重复：" + form.titleId);
                Assert.IsTrue(titleWords.Add(form.word), "头衔词形重复：" + form.word);
            }
            Assert.AreEqual(15, titleIds.Count, "D212：15 个头衔 id 各有一条词形");
            Assert.AreEqual(4, laethis.nameFormats.Count, "Laethis 应包含 2 个人名 + 聚落 + 物产格式");
            foreach (NameFormatDef format in laethis.nameFormats)
            {
                CollectionAssert.IsEmpty(NameGrammar.ValidateFormat(format, laethis), "格式应合法：" + format.formatId);
            }
            Assert.AreEqual("Rik", TitleNaming.FindTitleWord(laethis, "title_king"), "D212：保留既有 king 词形 Rik");
            Assert.AreEqual("Duk", TitleNaming.FindTitleWord(laethis, "title_duke"), "D212：补齐此前缺失的 duke 词形");
            Assert.AreEqual("Rik X", TitleNaming.ComposeRulerTitle("X", "title_king", "王", laethis), "D212：头衔前置式拼装");
            Assert.AreEqual("Duk X", TitleNaming.ComposeRulerTitle("X", "title_duke", "公爵", laethis), "D212：新补词形走同一模式");
            Assert.AreEqual("王 X", TitleNaming.ComposeRulerTitle("X", "title_missing_form", "王", laethis), "D212：未知头衔回退规范词");

            Assert.IsTrue(PersonNaming.HasPersonFormat(laethis), "Laethis 应有人名格式");
            Assert.IsFalse(string.IsNullOrEmpty(PersonNaming.GenerateNamePart(laethis, 0, 212, 1, 7)), "男性取名应非空");
            Assert.IsFalse(string.IsNullOrEmpty(PersonNaming.GenerateNamePart(laethis, 1, 212, 1, 8)), "女性取名应非空");
            string goods = GoodsNaming.Generate(laethis, "economy.metal.gold", new Random(212), out var goodsErrors);
            CollectionAssert.IsEmpty(goodsErrors, "物产命名应合法");
            Assert.IsFalse(string.IsNullOrEmpty(goods), "物产命名应非空");
            Assert.IsTrue(PersonNaming.GetDisplayStyle(laethis, true, out bool familyFirst, out string displaySeparator), "显示风格可解析");
            Assert.IsFalse(familyFirst, "Laethis 采用名先显示");
            Assert.AreEqual(" ", displaySeparator);
        }

        [Test]
        public void ModSemanticOverlay_MergesByConceptId()
        {
            string tempRoot = Path.Combine(Path.GetTempPath(), "myriad_mod_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(tempRoot, "Base/Language"));
                Directory.CreateDirectory(Path.Combine(tempRoot, "Mods/Language"));
                File.Copy(Path.Combine(StreamingRoot, "Language", "SemanticConcepts.json"),
                    Path.Combine(tempRoot, "Base/Language", "SemanticConcepts.json"));
                string modJson = "{\"artifact\":\"myriad-creation.semantic-concepts-mod-example\",\"version\":1,\"concepts\":["
                    + "{\"conceptId\":\"quality.great\",\"parentId\":\"quality\",\"semanticField\":\"quality\",\"gloss\":\"大（Mod 合并）\",\"anchorKind\":\"epithet\",\"anchorId\":\"epithet_great\",\"nameScopes\":[\"person\",\"dynasty\",\"polity\"],\"nameWeight\":6},"
                    + "{\"conceptId\":\"quality.serenity\",\"parentId\":\"quality\",\"semanticField\":\"quality\",\"gloss\":\"宁静\",\"anchorKind\":\"\",\"anchorId\":\"\",\"nameScopes\":[],\"nameWeight\":0}]}";
                File.WriteAllText(Path.Combine(tempRoot, "Mods/Language", "SemanticConcepts.json"), modJson);
                SemanticConceptCatalog.Initialize(tempRoot);
                Assert.AreEqual(294, SemanticConceptCatalog.Count, "D212：Mod 合并后保留 293 个基础概念并新增 1 个");
                SemanticConceptDef great;
                SemanticConceptDef serenity;
                Assert.IsTrue(SemanticConceptCatalog.TryGet("quality.great", out great), "被覆盖概念应可读取");
                StringAssert.Contains("Mod 合并", great.gloss, "D212：同 conceptId 的 Mod 条目应覆盖基础条目");
                Assert.IsTrue(SemanticConceptCatalog.TryGet("quality.serenity", out serenity), "Mod 新增概念应可读取");
                Assert.IsFalse(SemanticConceptCatalog.IsNameable("quality.serenity"), "D212：Mod 新增概念无锚点不得进入命名空间");
                Assert.AreEqual(0, serenity.nameScopes.Count);
                Assert.AreEqual(0, serenity.nameWeight);
            }
            finally
            {
                SemanticConceptCatalog.Reset();
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, true);
                }
            }
        }

        [Test]
        public void LanguageEngine_CompilesProfilesAndResolvesFallbacks()
        {
            LanguageDef laethis = LoadLaethis();
            List<string> issues = LanguageEngine.Initialize(new[] { laethis });
            CollectionAssert.IsEmpty(issues, "Laethis 引擎校验不应有问题");
            Assert.IsTrue(LanguageEngine.IsInitialized);
            Assert.AreEqual(1, LanguageEngine.ProfileCount);
            Assert.AreSame(laethis, LanguageEngine.DefaultLanguage, "唯一可用语言应成为默认语言");
            LanguageProfile profile = LanguageEngine.GetProfile("laethis_lang");
            Assert.IsNotNull(profile);
            Assert.IsTrue(profile.IsUsable);
            CollectionAssert.Contains(profile.SupportedScopes, NamingScopes.Person);
            CollectionAssert.Contains(profile.SupportedScopes, NamingScopes.Settlement);
            CollectionAssert.Contains(profile.SupportedScopes, NamingScopes.Goods);

            bool usedFallback;
            LanguageDef resolved = LanguageEngine.ResolveLanguageForCulture(7, id => id == 7 ? "laethis_lang" : null, out usedFallback);
            Assert.AreSame(laethis, resolved);
            Assert.IsFalse(usedFallback, "文化有语言绑定时不触发回退");
            LanguageDef fallback = LanguageEngine.ResolveLanguageForCulture(99, id => id == 7 ? "laethis_lang" : null, out usedFallback);
            Assert.AreSame(laethis, fallback);
            Assert.IsTrue(usedFallback, "文化语言缺失时回退默认语言");

            LanguageDef fromMissingId;
            Assert.IsFalse(LanguageEngine.TryResolveLanguage("missing_lang", out fromMissingId));
            Assert.IsTrue(LanguageEngine.TryResolveOrFallback("missing_lang", out fromMissingId));
            Assert.AreSame(laethis, fromMissingId);
            Assert.AreEqual("Rik X", LanguageEngine.ComposeTitle(null, "X", "title_king", "王"), "空语言经引擎回退默认语言");
            string settlement = LanguageEngine.GenerateSettlement(laethis, "city", new Random(214), out var settlementErrors);
            CollectionAssert.IsEmpty(settlementErrors);
            Assert.IsTrue(settlement.EndsWith("hold"), "聚落名应使用 city 后缀 hold：" + settlement);
            string given; string family;
            Assert.IsTrue(LanguageEngine.TryGeneratePerson(laethis, true, new NameGrammarContext(), new Random(215), out given, out family, out var personErrors));
            CollectionAssert.IsEmpty(personErrors);
            Assert.IsNotEmpty(given);
            string goods = LanguageEngine.GenerateGoods(laethis, "economy.metal.gold", new Random(1), out var goodsErrors);
            CollectionAssert.IsEmpty(goodsErrors);
            Assert.AreEqual("Aur", goods);
        }

        [Test]
        public void LanguageMerge_ModOverlayKeepsBaseAndUpsertsById()
        {
            LanguageDef target = LoadLaethis();
            int baseLexicon = target.lexicon.Count;
            int baseFormats = target.nameFormats.Count;
            int baseTitles = target.titleForms.Count;
            int baseSuffixes = target.placeSuffixes.Count;
            string baseFamily = target.familyId;
            string basePattern = target.titlePattern;
            string baseDuke = TitleNaming.FindTitleWord(target, "title_duke");

            var overlay = new LanguageDef { languageId = "laethis_lang", glottocode = "mod-x", titlePattern = "" };
            overlay.maleNames.Add("ModMale");
            overlay.lexicon.Add(new LexemeDef("test.mod.only", "Modded", "noun"));
            overlay.lexicon.Add(new LexemeDef("nature.landform.mountain", "KarnMod", "noun"));
            overlay.titleForms.Add(new TitleFormDef { titleId = "title_king", word = "RikMod" });
            overlay.placeSuffixes.Add(new PlaceSuffixDef { semantic = "city", word = "tun" });
            LanguageMergeUtility.MergeInto(target, overlay);

            Assert.AreEqual("mod-x", target.glottocode, "非空标量覆盖");
            Assert.AreEqual(baseFamily, target.familyId, "空标量不覆盖");
            Assert.AreEqual(basePattern, target.titlePattern, "空 titlePattern 不覆盖");
            Assert.AreEqual(baseLexicon + 1, target.lexicon.Count, "词库按 conceptId 覆盖+追加");
            Assert.AreEqual(baseFormats, target.nameFormats.Count, "格式按 formatId 覆盖");
            Assert.AreEqual(baseTitles + 1, target.titleForms.Count, "头衔词形按 titleId 覆盖+追加");
            Assert.AreEqual(baseSuffixes + 1, target.placeSuffixes.Count, "聚落后缀按 semantic 覆盖+追加");
            Assert.AreEqual("RikMod", TitleNaming.FindTitleWord(target, "title_king"));
            Assert.AreEqual(baseDuke, TitleNaming.FindTitleWord(target, "title_duke"));
            Assert.AreEqual("tun", FindSuffixWord(target, "city"));
            Assert.AreEqual("KarnMod", target.lexicon[0].form, "覆盖保持词位顺序");
            Assert.AreEqual("Aur", LanguageEngine.GenerateGoods(target, "economy.metal.gold", new Random(1), out var goodsErrors));
            CollectionAssert.IsEmpty(goodsErrors);

            List<string> issues = LanguageEngine.Initialize(new[] { target });
            CollectionAssert.IsEmpty(issues, "合并后的语言应通过引擎校验");
            Assert.AreEqual("RikMod X", LanguageEngine.ComposeTitle(target, "X", "title_king", "王"));
        }

        private static string FindSuffixWord(LanguageDef language, string semantic)
        {
            foreach (PlaceSuffixDef suffix in language.placeSuffixes)
            {
                if (suffix.semantic == semantic)
                {
                    return suffix.word;
                }
            }
            return null;
        }
    }
}
