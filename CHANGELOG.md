# Changelog

## [3.2.1](https://github.com/intility/json-api-toolkit/compare/v3.2.0...v3.2.1) (2026-12-29)


### Bug Fixes

* **ci:** pass path separator to git add in mark-dependents ([#319](https://github.com/intility/json-api-toolkit/issues/319)) ([@erlendellefsen](https://github.com/erlendellefsen)) ([6966464](https://github.com/intility/json-api-toolkit/commit/696646435e3a34da45dc5e7c805499a1d79da2ed))
* **justfile:** install TypeScript deps when missing ([#321](https://github.com/intility/json-api-toolkit/issues/321)) ([@erlendellefsen](https://github.com/erlendellefsen)) ([ed7df83](https://github.com/intility/json-api-toolkit/commit/ed7df83648b64b910350237bcf78dcb20b180654))


### Performance Improvements

* **filtering:** send filter values as SQL parameters ([#334](https://github.com/intility/json-api-toolkit/issues/334)) ([@erlendellefsen](https://github.com/erlendellefsen)) ([efa1bf9](https://github.com/intility/json-api-toolkit/commit/efa1bf93e6dbb4e139f4281f006c0b122ef9f78d))


### Build System

* Bump the nuget group with 1 update ([#332](https://github.com/intility/json-api-toolkit/issues/332)) ([@dependabot](https://github.com/dependabot)[bot]) ([e9cb527](https://github.com/intility/json-api-toolkit/commit/e9cb5275d36da0b9072c617b92f8f0746246e572))


### CI

* **deps:** Bump the github-actions group across 1 directory with 7 updates ([#333](https://github.com/intility/json-api-toolkit/issues/333)) ([@dependabot](https://github.com/dependabot)[bot]) ([1dd16e4](https://github.com/intility/json-api-toolkit/commit/1dd16e40aa77999056444eec3dec3386ec8ae2f7))
* **query-metrics:** run base and head integration tests in parallel ([#326](https://github.com/intility/json-api-toolkit/issues/326)) ([@erlendellefsen](https://github.com/erlendellefsen)) ([ffd9de3](https://github.com/intility/json-api-toolkit/commit/ffd9de399f962b5909d48b1705ba18c6b60dc8a1))
* **query-metrics:** skip pull requests that do not change .NET code ([#324](https://github.com/intility/json-api-toolkit/issues/324)) ([@erlendellefsen](https://github.com/erlendellefsen)) ([83794ea](https://github.com/intility/json-api-toolkit/commit/83794eaa163645332479adc46111fd63b3b57265))
* run .NET test projects in parallel jobs ([#327](https://github.com/intility/json-api-toolkit/issues/327)) ([@erlendellefsen](https://github.com/erlendellefsen)) ([c58b9e3](https://github.com/intility/json-api-toolkit/commit/c58b9e34bdccabe350b3b71ff48e2c0e0861464b))
* run path filters inside gated jobs ([#329](https://github.com/intility/json-api-toolkit/issues/329)) ([@erlendellefsen](https://github.com/erlendellefsen)) ([eb96dee](https://github.com/intility/json-api-toolkit/commit/eb96deee3341fe8a5998ecafc980c95f332267ce))

## [3.2.0](https://github.com/intility/json-api-toolkit/compare/v3.1.1...v3.2.0) (2026-12-23)


### Features

* **client:** add typed .NET client and split package releases ([#317](https://github.com/intility/json-api-toolkit/issues/317)) ([454bac0](https://github.com/intility/json-api-toolkit/commit/454bac04e0e230b7befbaefb74499a90eb28aec2))

## [3.1.1](https://github.com/intility/json-api-toolkit/compare/v3.1.0...v3.1.1) (2026-12-21)


### Bug Fixes

* **projection:** preserve JSON property names and derived properties ([#315](https://github.com/intility/json-api-toolkit/issues/315)) ([f5a30ac](https://github.com/intility/json-api-toolkit/commit/f5a30acfaa7a2e67b6bf82a8a4b32ef58cbd7710)), closes [#314](https://github.com/intility/json-api-toolkit/issues/314)

## [3.1.0](https://github.com/intility/json-api-toolkit/compare/v3.0.0...v3.1.0) (2026-12-21)


### Features

* **query-metrics:** improve report layout and raise warning threshold ([#313](https://github.com/intility/json-api-toolkit/issues/313)) ([b48907c](https://github.com/intility/json-api-toolkit/commit/b48907c070c01c756365e24876af26b9a89d8972))


### Bug Fixes

* **querying:** respect EF Core query splitting behavior for includes ([#297](https://github.com/intility/json-api-toolkit/issues/297)) ([6218a38](https://github.com/intility/json-api-toolkit/commit/6218a38580beaeebb71ee9f7be2a0774b98c22f3)), closes [#296](https://github.com/intility/json-api-toolkit/issues/296)


### CI

* **query-metrics:** add query metrics check against base branch ([#310](https://github.com/intility/json-api-toolkit/issues/310)) ([bd5f094](https://github.com/intility/json-api-toolkit/commit/bd5f094c26f4607392a8b4467333524ec0183f8e)), closes [#304](https://github.com/intility/json-api-toolkit/issues/304)
* **query-metrics:** publish query metrics report to PR artifacts ([#311](https://github.com/intility/json-api-toolkit/issues/311)) ([35e9ad4](https://github.com/intility/json-api-toolkit/commit/35e9ad404de2920a2bffd9e43a7774e8344c340e)), closes [#305](https://github.com/intility/json-api-toolkit/issues/305)

## [3.0.0](https://github.com/intility/json-api-toolkit/compare/v2.4.0...v3.0.0) (2026-12-18)


### ⚠ BREAKING CHANGES

* **config:** remove obsolete MaxFilterDepth option ([#289](https://github.com/intility/json-api-toolkit/issues/289))
* dual-target net10.0 and net11.0 ([#281](https://github.com/intility/json-api-toolkit/issues/281))

### Bug Fixes

* **controller:** set explicit order on json api exception filter ([#287](https://github.com/intility/json-api-toolkit/issues/287)) ([9ac593f](https://github.com/intility/json-api-toolkit/commit/9ac593f57d5e01a2d5b0e36143652eeb4f472252)), closes [#165](https://github.com/intility/json-api-toolkit/issues/165)
* **parsing:** make filter separator private and immutable ([#270](https://github.com/intility/json-api-toolkit/issues/270)) ([1569281](https://github.com/intility/json-api-toolkit/commit/1569281e4818facdaac1931d4b1693b6f6cbe051)), closes [#133](https://github.com/intility/json-api-toolkit/issues/133)
* **projection:** narrow catch-all in TryApplyDatabaseProjectionAsync ([#271](https://github.com/intility/json-api-toolkit/issues/271)) ([64e488c](https://github.com/intility/json-api-toolkit/commit/64e488cd6e13e822eac6bacbb6a364f8d5152610)), closes [#135](https://github.com/intility/json-api-toolkit/issues/135)
* **query:** use DI parser in AllowedIncludes attribute ([#266](https://github.com/intility/json-api-toolkit/issues/266)) ([eb19bad](https://github.com/intility/json-api-toolkit/commit/eb19bade59c6db41b7cab1e7c080364837f8a4a7)), closes [#134](https://github.com/intility/json-api-toolkit/issues/134)
* **security:** resolve code scanning alerts ([#294](https://github.com/intility/json-api-toolkit/issues/294)) ([d7237e2](https://github.com/intility/json-api-toolkit/commit/d7237e2932cc9b60fabea44259a295b29e55cf2f))
* **security:** resolve security alerts ([#291](https://github.com/intility/json-api-toolkit/issues/291)) ([0ffac7a](https://github.com/intility/json-api-toolkit/commit/0ffac7a3a45d5dd864a5045861afc96c0098688b))


### Performance Improvements

* **querying:** match id tie-breaker direction to sort ([#295](https://github.com/intility/json-api-toolkit/issues/295)) ([38b48f8](https://github.com/intility/json-api-toolkit/commit/38b48f82e0b3eebf38b499dc6d8ad6d4c36e6a6b))


### Code Refactoring

* **config:** remove obsolete MaxFilterDepth option ([#289](https://github.com/intility/json-api-toolkit/issues/289)) ([b7fc34f](https://github.com/intility/json-api-toolkit/commit/b7fc34fc2f408c01d5797e3e8c10272f6ec5e8d6)), closes [#283](https://github.com/intility/json-api-toolkit/issues/283)


### Documentation

* unwrap remaining docs pages to one sentence per line ([#285](https://github.com/intility/json-api-toolkit/issues/285)) ([a19c933](https://github.com/intility/json-api-toolkit/commit/a19c933d8bb45a11cf2cd72825313ac48d56a00e))


### Build System

* Bump the nuget group with 1 update ([#293](https://github.com/intility/json-api-toolkit/issues/293)) ([4c7f4ab](https://github.com/intility/json-api-toolkit/commit/4c7f4ab795381227274820f3e5009f17c055297b))
* **deps:** Bump dotnet-sdk from 11.0.100 to 11.0.101 in the dotnet-sdk group across 1 directory ([#292](https://github.com/intility/json-api-toolkit/issues/292)) ([992df32](https://github.com/intility/json-api-toolkit/commit/992df324a87f92f44467aafc818028c63d6ef4b5))
* **deps:** migrate to central package management ([#280](https://github.com/intility/json-api-toolkit/issues/280)) ([7b8a37f](https://github.com/intility/json-api-toolkit/commit/7b8a37fc28a5f3518298876d46fedea55d78e081)), closes [#136](https://github.com/intility/json-api-toolkit/issues/136)
* dual-target net10.0 and net11.0 ([#281](https://github.com/intility/json-api-toolkit/issues/281)) ([f8b86e8](https://github.com/intility/json-api-toolkit/commit/f8b86e8247cd04bb6d917a3fdc191475ee66d039))
* enable analyzers and warnings as errors ([#273](https://github.com/intility/json-api-toolkit/issues/273)) ([84c9b98](https://github.com/intility/json-api-toolkit/commit/84c9b980900ca81e1aa5c83c82494f0308177b1f)), closes [#140](https://github.com/intility/json-api-toolkit/issues/140)
* **typescript:** migrate client from deno to vite+ ([#276](https://github.com/intility/json-api-toolkit/issues/276)) ([7361914](https://github.com/intility/json-api-toolkit/commit/7361914da8cc6ebe2222ee09f3e1bc6d6bb2bf0c)), closes [#243](https://github.com/intility/json-api-toolkit/issues/243)


### CI

* **deps:** Bump the github-actions group across 1 directory with 4 updates ([#278](https://github.com/intility/json-api-toolkit/issues/278)) ([035179d](https://github.com/intility/json-api-toolkit/commit/035179d4014bcfca5ea252b966f9026bc9e25dc1))
* **docs:** install .NET 10 SDK for dotnet-api-docs ([#290](https://github.com/intility/json-api-toolkit/issues/290)) ([08c7a61](https://github.com/intility/json-api-toolkit/commit/08c7a6153e82bc318bf300c807bc38f4d28378b5))
* enable NuGet caching in workflows ([#269](https://github.com/intility/json-api-toolkit/issues/269)) ([8236dee](https://github.com/intility/json-api-toolkit/commit/8236dee9ae2c3c8f8fe97b73e2adf68d3044b20e)), closes [#137](https://github.com/intility/json-api-toolkit/issues/137)
* pin typegen snapshot to the same-run toolkit version ([#288](https://github.com/intility/json-api-toolkit/issues/288)) ([79b2a44](https://github.com/intility/json-api-toolkit/commit/79b2a440e8c2a6b98513b5c32330e7d6eddf413b)), closes [#282](https://github.com/intility/json-api-toolkit/issues/282)
* **workflows:** move permissions from workflow to job level ([#286](https://github.com/intility/json-api-toolkit/issues/286)) ([e6dd50a](https://github.com/intility/json-api-toolkit/commit/e6dd50aed8e2468f766559be9160d7bf328a3042)), closes [#138](https://github.com/intility/json-api-toolkit/issues/138)

## [2.4.0](https://github.com/intility/json-api-toolkit/compare/v2.3.1...v2.4.0) (2026-12-17)


### Features

* **typegen:** emit resource descriptors and use them for honest hydration ([f230f39](https://github.com/intility/json-api-toolkit/commit/f230f39ca8f7c3967924d3a99c1db09dc15fc331))
* TypeScript client v1 groundwork, TypeGen, and AllowedCustomFilterKeys ([#210](https://github.com/intility/json-api-toolkit/issues/210)) ([f230f39](https://github.com/intility/json-api-toolkit/commit/f230f39ca8f7c3967924d3a99c1db09dc15fc331))


### Bug Fixes

* **query:** append id tie-breaker to sort before pagination ([#264](https://github.com/intility/json-api-toolkit/issues/264)) ([c0ea60d](https://github.com/intility/json-api-toolkit/commit/c0ea60d897bdef9cf7ac5267f43d6b7d35cc0800))
* remove unused Intility.Logging.AspNetCore dependency ([#242](https://github.com/intility/json-api-toolkit/issues/242)) ([846e677](https://github.com/intility/json-api-toolkit/commit/846e677baae737c1b800eef117550ad405b9ec01))


### Build System

* Bump the backend group with 1 update ([#230](https://github.com/intility/json-api-toolkit/issues/230)) ([ad62198](https://github.com/intility/json-api-toolkit/commit/ad621987b6eb70f58d8fa1c7695410c5d3ed257c))
* **deps:** Bump intility-bifrost-zensical from 0.1.2 to 0.4.0 in /docs in the pip group across 1 directory ([#261](https://github.com/intility/json-api-toolkit/issues/261)) ([81cabf5](https://github.com/intility/json-api-toolkit/commit/81cabf5ffb806c3d1401c9468dd3cac35707ac29))


### CI

* apply secmgmt repo standards ([ce7d6a1](https://github.com/intility/json-api-toolkit/commit/ce7d6a181e6c3853137294733bdc64f8c961f079))
* **deps:** Bump the github-actions group across 1 directory with 5 updates ([#246](https://github.com/intility/json-api-toolkit/issues/246)) ([53a32dd](https://github.com/intility/json-api-toolkit/commit/53a32dda011b71687780094766c89e0faf415c40))
* **deps:** Bump the github-actions group across 1 directory with 5 updates ([#254](https://github.com/intility/json-api-toolkit/issues/254)) ([ae2f88b](https://github.com/intility/json-api-toolkit/commit/ae2f88b14e24cc8756c8d7a229c3947cfc5673ff))
* **deps:** Bump the github-actions group across 1 directory with 5 updates ([#262](https://github.com/intility/json-api-toolkit/issues/262)) ([cd88e2f](https://github.com/intility/json-api-toolkit/commit/cd88e2fdb9bbfa1afb2d2ec355529be2000c1355))
* **deps:** Bump the github-actions group with 3 updates ([#228](https://github.com/intility/json-api-toolkit/issues/228)) ([8c6d660](https://github.com/intility/json-api-toolkit/commit/8c6d66096eaa9f54397b493941e51b16b91ad927))

## [2.3.1](https://github.com/intility/json-api-toolkit/compare/v2.3.0...v2.3.1) (2026-09-15)


### Bug Fixes

* apply date-only filters as a whole-day range ([#225](https://github.com/intility/json-api-toolkit/issues/225)) ([7556f15](https://github.com/intility/json-api-toolkit/commit/7556f15702a8a70da273d8ffca4301cf5a7f901f))
* extend date-only Le filters to end of day ([#224](https://github.com/intility/json-api-toolkit/issues/224)) ([2908d92](https://github.com/intility/json-api-toolkit/commit/2908d922951bba711a1bd6c88518d1c7ad188ead))


### Build System

* Bump the backend group with 1 update ([#218](https://github.com/intility/json-api-toolkit/issues/218)) ([16bdd56](https://github.com/intility/json-api-toolkit/commit/16bdd565fcd07ea96f75f6febf9634d62d6164ae))
* Bump the backend group with 4 updates ([#221](https://github.com/intility/json-api-toolkit/issues/221)) ([95cf78b](https://github.com/intility/json-api-toolkit/commit/95cf78bf64430b29115220afc6629cda202ff35a))


### CI

* **deps:** Bump actions/deploy-pages from 5.0.0 to 5.0.1 in the github-actions group ([#222](https://github.com/intility/json-api-toolkit/issues/222)) ([aa95a14](https://github.com/intility/json-api-toolkit/commit/aa95a14629f4a70c0b8104f0177f9e73c1e1051c))
* **deps:** Bump actions/deploy-pages in the github-actions group ([aa95a14](https://github.com/intility/json-api-toolkit/commit/aa95a14629f4a70c0b8104f0177f9e73c1e1051c))

## [2.3.0](https://github.com/intility/json-api-toolkit/compare/v2.2.0...v2.3.0) (2026-09-07)


### Features

* unify fields[] type naming via [JsonApiResource] (opt-in) ([#209](https://github.com/intility/json-api-toolkit/issues/209)) ([969cb06](https://github.com/intility/json-api-toolkit/commit/969cb061ffc70225edcb493d6aa6aff9cc8dad84))


### Bug Fixes

* use Path.Join instead of Path.Combine in CLI test ([#213](https://github.com/intility/json-api-toolkit/issues/213)) ([396d240](https://github.com/intility/json-api-toolkit/commit/396d2406d46b4be715e20e85b5a5639b171822ca))


### Code Refactoring

* use LINQ Where in pagination link builder ([#212](https://github.com/intility/json-api-toolkit/issues/212)) ([1aa373a](https://github.com/intility/json-api-toolkit/commit/1aa373aeadec9c55d919874b4846511f4a6bde97))


### Build System

* **deps:** Bump intility-bifrost-mkdocs from 0.7.1 to 0.9.0 in /docs in the docs group ([#208](https://github.com/intility/json-api-toolkit/issues/208)) ([6347be5](https://github.com/intility/json-api-toolkit/commit/6347be5908926b09309c6b56a353b5045e63154e))
* **deps:** Bump intility-bifrost-mkdocs in /docs in the docs group ([6347be5](https://github.com/intility/json-api-toolkit/commit/6347be5908926b09309c6b56a353b5045e63154e))


### CI

* **codeql:** exclude ContractApi test fixture from alerts ([#214](https://github.com/intility/json-api-toolkit/issues/214)) ([9bb8c02](https://github.com/intility/json-api-toolkit/commit/9bb8c02042e15c60a4edc5264abafd6b641d65f6))
* **dependabot:** update groupings and add pip for the docs page ([#206](https://github.com/intility/json-api-toolkit/issues/206)) ([3dc2932](https://github.com/intility/json-api-toolkit/commit/3dc2932d83d5db30759c713315a9f3076bcd637d))
* **deps:** Bump the github-actions group with 2 updates ([#219](https://github.com/intility/json-api-toolkit/issues/219)) ([4a6bdd3](https://github.com/intility/json-api-toolkit/commit/4a6bdd3ca2a1b696c5ed7c44c1e6e6cc2dcfeaee))

## [2.2.0](https://github.com/intility/json-api-toolkit/compare/v2.1.8...v2.2.0) (2026-08-25)


### Features

* add opt-in strict query validation ([#199](https://github.com/intility/json-api-toolkit/issues/199)) ([1a1a323](https://github.com/intility/json-api-toolkit/commit/1a1a3231a2ccb815cd5ff4f1fe842d723402a6d7))
* preserve query string in pagination links (opt-in) ([#200](https://github.com/intility/json-api-toolkit/issues/200)) ([f2ebc68](https://github.com/intility/json-api-toolkit/commit/f2ebc686d0c0e563afff4ea83f6d6fb52f45bf5d))
* **typegen:** add jsonapi-typegen dotnet tool ([#204](https://github.com/intility/json-api-toolkit/issues/204)) ([2e720b8](https://github.com/intility/json-api-toolkit/commit/2e720b8b10e7fb4d4ce8de2c7e712ded76f8d689))


### Code Refactoring

* consolidate filter builders into FilterExpressionComposer ([#195](https://github.com/intility/json-api-toolkit/issues/195)) ([4c7cd01](https://github.com/intility/json-api-toolkit/commit/4c7cd0162bcd51becd6fe1b5d15f6e95a725c3f7))
* **filtering:** consolidate filter builders into FilterExpressionCo ([4c7cd01](https://github.com/intility/json-api-toolkit/commit/4c7cd0162bcd51becd6fe1b5d15f6e95a725c3f7))


### CI

* **actions:** Bump github/codeql-action/analyze from 4.37.7 to 4.37.8 ([#202](https://github.com/intility/json-api-toolkit/issues/202)) ([71af8fb](https://github.com/intility/json-api-toolkit/commit/71af8fb72830212a2130b547af8deb236a934581))
* **actions:** Bump github/codeql-action/init from 4.37.7 to 4.37.8 ([#203](https://github.com/intility/json-api-toolkit/issues/203)) ([204b739](https://github.com/intility/json-api-toolkit/commit/204b73904fa7670a8f370fd0673eb14c477a6bc9))
* check typegen output for drift in CI ([#205](https://github.com/intility/json-api-toolkit/issues/205)) ([309e7eb](https://github.com/intility/json-api-toolkit/commit/309e7eb1b0c7704cc5e07c536d4b750143057da2))


### Tests

* add ContractApi sample and TS contract test suite ([#197](https://github.com/intility/json-api-toolkit/issues/197)) ([716af3c](https://github.com/intility/json-api-toolkit/commit/716af3c5c4d85cbc197d2983c3adfd9b6e616167))

## [2.1.8](https://github.com/intility/json-api-toolkit/compare/v2.1.7...v2.1.8) (2026-08-20)


### Build System

* **nuget:** Bump Intility.Logging.AspNetCore from 3.1.5 to 3.1.6 ([#186](https://github.com/intility/json-api-toolkit/issues/186)) ([2ff73de](https://github.com/intility/json-api-toolkit/commit/2ff73de1a42f1f86294ac437fa6fae1b862fc978))
* **nuget:** Bump the microsoft group with 5 updates ([#191](https://github.com/intility/json-api-toolkit/issues/191)) ([76f91f6](https://github.com/intility/json-api-toolkit/commit/76f91f62ed438fb184fd8a53a3ca6e55004a3020))
* **nuget:** Bump xunit.runner.visualstudio from 3.1.5 to 4.0.0 ([#194](https://github.com/intility/json-api-toolkit/issues/194)) ([4902118](https://github.com/intility/json-api-toolkit/commit/4902118c90c458e01e11e8b1899fa3d08e1ff76c))


### CI

* **actions:** Bump astral-sh/setup-uv from 9.0.0 to 10.0.1 ([#193](https://github.com/intility/json-api-toolkit/issues/193)) ([826abbb](https://github.com/intility/json-api-toolkit/commit/826abbb8649be07d3b833d24938f98fe397e8715))
* **actions:** Bump dorny/paths-filter from 4.0.2 to 4.0.3 ([#185](https://github.com/intility/json-api-toolkit/issues/185)) ([beda9c5](https://github.com/intility/json-api-toolkit/commit/beda9c53a12a4c521bab86cb0a1dc2f71809b77d))
* **actions:** Bump github/codeql-action/analyze from 4.37.4 to 4.37.6 ([#187](https://github.com/intility/json-api-toolkit/issues/187)) ([25404a6](https://github.com/intility/json-api-toolkit/commit/25404a674ed4f2ba3c36b73ecc998a8953a4e7c0))
* **actions:** Bump github/codeql-action/analyze from 4.37.6 to 4.37.7 ([#192](https://github.com/intility/json-api-toolkit/issues/192)) ([8069fdc](https://github.com/intility/json-api-toolkit/commit/8069fdc5741d9989bddbdfe2e1c72553d3b85324))
* **actions:** Bump github/codeql-action/init from 4.37.4 to 4.37.6 ([#188](https://github.com/intility/json-api-toolkit/issues/188)) ([b58ddc9](https://github.com/intility/json-api-toolkit/commit/b58ddc90f845101bcae79a33501ba0f6d159a4fe))
* **actions:** Bump github/codeql-action/init from 4.37.6 to 4.37.7 ([#190](https://github.com/intility/json-api-toolkit/issues/190)) ([d104463](https://github.com/intility/json-api-toolkit/commit/d104463843997ae8740640091e168cf78a619aa3))

## [2.1.7](https://github.com/intility/json-api-toolkit/compare/v2.1.6...v2.1.7) (2026-08-04)


### Build System

* **nuget:** Bump the microsoft group with 4 updates ([#170](https://github.com/intility/json-api-toolkit/issues/170)) ([5ec62c2](https://github.com/intility/json-api-toolkit/commit/5ec62c2d5ce138ea71f6ec31fbd5be638bca598d))
* **nuget:** Bump the microsoft group with 5 updates ([#179](https://github.com/intility/json-api-toolkit/issues/179)) ([ae4aeee](https://github.com/intility/json-api-toolkit/commit/ae4aeee5911b63ae8cee3e711de878a7ce6fffdd))


### CI

* **actions:** Bump actions/checkout from 6.0.3 to 7.0.0 ([#172](https://github.com/intility/json-api-toolkit/issues/172)) ([8ef4f37](https://github.com/intility/json-api-toolkit/commit/8ef4f3768b0a04a6612f5f35812a5cd0cf360089))
* **actions:** Bump actions/checkout from 7.0.0 to 7.0.1 ([#183](https://github.com/intility/json-api-toolkit/issues/183)) ([0a72b34](https://github.com/intility/json-api-toolkit/commit/0a72b34f3c07ada76fe0a595c772b2608e05004f))
* **actions:** Bump actions/setup-dotnet from 5.3.0 to 5.4.0 ([#173](https://github.com/intility/json-api-toolkit/issues/173)) ([5797785](https://github.com/intility/json-api-toolkit/commit/57977854859578e8d48b09b54376859ec1030114))
* **actions:** Bump actions/setup-dotnet from 5.4.0 to 6.0.0 ([#184](https://github.com/intility/json-api-toolkit/issues/184)) ([b9653c6](https://github.com/intility/json-api-toolkit/commit/b9653c668c21655ed0f02de5c3ecc0d942836664))
* **actions:** Bump astral-sh/setup-uv from 8.2.0 to 8.3.0 ([#175](https://github.com/intility/json-api-toolkit/issues/175)) ([37ccaf9](https://github.com/intility/json-api-toolkit/commit/37ccaf9b7b15ea370390316522c47e1571e934f3))
* **actions:** Bump astral-sh/setup-uv from 8.3.0 to 9.0.0 ([#181](https://github.com/intility/json-api-toolkit/issues/181)) ([c0403ca](https://github.com/intility/json-api-toolkit/commit/c0403ca4e895e14ae5fd9ad92192d4b09dd4ab36))
* **actions:** Bump dorny/paths-filter from 4.0.1 to 4.0.2 ([#177](https://github.com/intility/json-api-toolkit/issues/177)) ([26d597d](https://github.com/intility/json-api-toolkit/commit/26d597d08c27375d45fd7c70fe18794627f51b03))
* **actions:** Bump github/codeql-action/analyze from 4.36.2 to 4.36.3 ([#178](https://github.com/intility/json-api-toolkit/issues/178)) ([4dd8af4](https://github.com/intility/json-api-toolkit/commit/4dd8af4af35cd69dcbfee0f74f0beb0234547de2))
* **actions:** Bump github/codeql-action/analyze from 4.36.3 to 4.37.4 ([#180](https://github.com/intility/json-api-toolkit/issues/180)) ([e83c631](https://github.com/intility/json-api-toolkit/commit/e83c631fe22fd89d7b8f89a909904d5b52364d32))
* **actions:** Bump github/codeql-action/init from 4.36.2 to 4.36.3 ([#176](https://github.com/intility/json-api-toolkit/issues/176)) ([9754c66](https://github.com/intility/json-api-toolkit/commit/9754c6661bded781e26bf3049f4af375e79e624e))
* **actions:** Bump github/codeql-action/init from 4.36.3 to 4.37.4 ([#182](https://github.com/intility/json-api-toolkit/issues/182)) ([537dfc0](https://github.com/intility/json-api-toolkit/commit/537dfc048f1811ae6abd7b1dc5b875ab231204a4))

## [2.1.6](https://github.com/intility/json-api-toolkit/compare/v2.1.5...v2.1.6) (2026-06-09)


### Build System

* **nuget:** Bump csharpier from 1.2.6 to 1.3.0 ([#168](https://github.com/intility/json-api-toolkit/issues/168)) ([ed2417e](https://github.com/intility/json-api-toolkit/commit/ed2417e089041298c3c10ea05351d84a6fb8db06))
* **nuget:** Bump Intility.Logging.AspNetCore from 3.1.4 to 3.1.5 ([#169](https://github.com/intility/json-api-toolkit/issues/169)) ([3e609bf](https://github.com/intility/json-api-toolkit/commit/3e609bf53322dab375604e98ccdd48daf39e59a9))
* **nuget:** Bump the microsoft group with 1 update ([#163](https://github.com/intility/json-api-toolkit/issues/163)) ([bfd6711](https://github.com/intility/json-api-toolkit/commit/bfd6711b2f6bed901daaef47d0dc161fc42e5f99))


### CI

* **actions:** Bump actions/checkout from 6.0.2 to 6.0.3 ([#160](https://github.com/intility/json-api-toolkit/issues/160)) ([b2e2d24](https://github.com/intility/json-api-toolkit/commit/b2e2d24d68cf9e688e3ca1e893b701b3ab9efd37))
* **actions:** Bump actions/setup-dotnet from 5.2.0 to 5.3.0 ([#161](https://github.com/intility/json-api-toolkit/issues/161)) ([8600fe5](https://github.com/intility/json-api-toolkit/commit/8600fe5ee278a37bffa0211c3977b79ca687141d))
* **actions:** Bump astral-sh/setup-uv from 8.1.0 to 8.2.0 ([#167](https://github.com/intility/json-api-toolkit/issues/167)) ([6da0317](https://github.com/intility/json-api-toolkit/commit/6da0317269e81d201801aac9082c3629025619f3))
* **actions:** Bump github/codeql-action from 4.36.0 to 4.36.1 ([#162](https://github.com/intility/json-api-toolkit/issues/162)) ([f1a33c3](https://github.com/intility/json-api-toolkit/commit/f1a33c366ef71e758a27c1ff82b7853f6bb870f6))
* **actions:** Bump github/codeql-action from 4.36.1 to 4.36.2 ([#166](https://github.com/intility/json-api-toolkit/issues/166)) ([683a4bc](https://github.com/intility/json-api-toolkit/commit/683a4bc9d710a7e9c4078467165390f86d67d885))

## [2.1.5](https://github.com/intility/json-api-toolkit/compare/v2.1.4...v2.1.5) (2026-05-26)


### Build System

* **nuget:** Bump the microsoft group with 4 updates ([#159](https://github.com/intility/json-api-toolkit/issues/159)) ([9529545](https://github.com/intility/json-api-toolkit/commit/952954577c5632d68ecf8419b2282fb63fc8931b))
* **nuget:** Bump the testing group with 1 update ([#156](https://github.com/intility/json-api-toolkit/issues/156)) ([965f261](https://github.com/intility/json-api-toolkit/commit/965f2619435761bc7662abeab02475bed2feeea7))


### CI

* **actions:** Bump actions/create-github-app-token from 3.1.1 to 3.2.0 ([#153](https://github.com/intility/json-api-toolkit/issues/153)) ([b341e81](https://github.com/intility/json-api-toolkit/commit/b341e81b0a999de943925683ede573f788e8a981))
* **actions:** Bump github/codeql-action from 4.35.4 to 4.35.5 ([#154](https://github.com/intility/json-api-toolkit/issues/154)) ([b5c1479](https://github.com/intility/json-api-toolkit/commit/b5c147906a085c876c72b1af053be0bd59f9eb9d))
* **actions:** Bump github/codeql-action from 4.35.5 to 4.36.0 ([#158](https://github.com/intility/json-api-toolkit/issues/158)) ([dcb6bc1](https://github.com/intility/json-api-toolkit/commit/dcb6bc174c9e4f66e7c6d26e64c865baa6cdb446))

## [2.1.4](https://github.com/intility/json-api-toolkit/compare/v2.1.3...v2.1.4) (2026-05-11)


### Bug Fixes

* **nuget:** remove RID for packing ([ae35a48](https://github.com/intility/json-api-toolkit/commit/ae35a483201196f45b2c9f64e3c6e8f8d34fb5e0))
* **packaging:** remove RuntimeIdentifier that forced x64-specific builds ([a8d1eb8](https://github.com/intility/json-api-toolkit/commit/a8d1eb82e66ac59f48720984a6a5ce31bd1d86c2))

## [2.1.3](https://github.com/intility/json-api-toolkit/compare/v2.1.2...v2.1.3) (2026-05-11)


### Bug Fixes

* **packaging:** add icon and nuget-specific readme ([5c85ab8](https://github.com/intility/json-api-toolkit/commit/5c85ab80b8e51ec026f90b770ecc8078aae613ae))

## [2.1.2](https://github.com/intility/json-api-toolkit/compare/v2.1.1...v2.1.2) (2026-05-11)


### CI

* **actions:** Bump github/codeql-action from 4.35.3 to 4.35.4 ([#145](https://github.com/intility/json-api-toolkit/issues/145)) ([4bedc09](https://github.com/intility/json-api-toolkit/commit/4bedc09c5dc2f85cb025dbc603106fcd90ff6d5d))

## [2.1.1](https://github.com/intility/json-api-toolkit/compare/v2.1.0...v2.1.1) (2026-05-08)


### Code Refactoring

* **controller:** dedupe filter+include logic between `JsonApiQue… ([#132](https://github.com/intility/json-api-toolkit/issues/132)) ([07f69f5](https://github.com/intility/json-api-toolkit/commit/07f69f559b769a367755f1e1ca4c3b4cb201e64e))
* **filters:** split `NestedPropertyNavigator` into focused classes ([#130](https://github.com/intility/json-api-toolkit/issues/130)) ([9b602bd](https://github.com/intility/json-api-toolkit/commit/9b602bd35ce96c97cdc8ed1a4aa27d7cfeeb4ad1))


### Documentation

* rename repo URLs and restructure README for OSS ([#142](https://github.com/intility/json-api-toolkit/issues/142)) ([e149f61](https://github.com/intility/json-api-toolkit/commit/e149f61fc3ec1a9dc3f57897ff5157e31fec3738))
* update contributing guide for .NET 10 SDK and setup instructions ([82397c9](https://github.com/intility/json-api-toolkit/commit/82397c97d6b8417ef11911fe1b1b8b5315824670))
* update contributing guide to remove outdated information and clarify setup instructions ([a1d296d](https://github.com/intility/json-api-toolkit/commit/a1d296dd97939033bffc9a8c16b9b460cc5335c9))


### CI

* use GITHUB_TOKEN instead of NUGET_AUTH_TOKEN ([134eaa9](https://github.com/intility/json-api-toolkit/commit/134eaa98c530a5a880bc05c65b66fb8f5c80ec0a))

## [2.1.0](https://github.com/intility/Intility.JsonApiToolkit/compare/v2.0.1...v2.1.0) (2026-05-07)


### Features

* **docs:** migrate to mkdocs material with generated API reference ([#129](https://github.com/intility/Intility.JsonApiToolkit/issues/129)) ([765d46a](https://github.com/intility/Intility.JsonApiToolkit/commit/765d46a155b7fbd08d3b981766478b884243f0f7))
* **pagination:** return 404 when page exceeds total pages in strict mode ([#126](https://github.com/intility/Intility.JsonApiToolkit/issues/126)) ([b639fdd](https://github.com/intility/Intility.JsonApiToolkit/commit/b639fdd9ece2c7510bd3a558f05876288ad36b67))


### Bug Fixes

* correct casing for Intility.DotnetApiDocs in dotnet-tools configuration ([01ed721](https://github.com/intility/Intility.JsonApiToolkit/commit/01ed721092f687b126b0e6edf1190e198166cc0a))
* follow dotnet api docs rename ([abe8436](https://github.com/intility/Intility.JsonApiToolkit/commit/abe8436f56b97cff8f99c32049e5184736ee5f5f))


### Code Refactoring

* **controller:** extract EnforceStrictPagination from JsonApiQueryAsync ([#128](https://github.com/intility/Intility.JsonApiToolkit/issues/128)) ([e501631](https://github.com/intility/Intility.JsonApiToolkit/commit/e5016314063c4bf083c7fbafedd1a2dafe5deddc))

## [2.0.1](https://github.com/intility/Intility.JsonApiToolkit/compare/v2.0.0...v2.0.1) (2026-05-06)


### Bug Fixes

* **build:** reference root README.md in package ([ecbdb2a](https://github.com/intility/Intility.JsonApiToolkit/commit/ecbdb2a1ad73475350d1bcbad0f96656670075cd))
* **lockfile:** restore linux-musl-x64 RID section ([0c523f1](https://github.com/intility/Intility.JsonApiToolkit/commit/0c523f1183d9662872d0cd10354cdca3139a4153))

## [2.0.0](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.8.1...v2.0.0) (2026-05-05)


### ⚠ BREAKING CHANGES

* upgrade to .NET 10 ([#112](https://github.com/intility/Intility.JsonApiToolkit/issues/112))

### Features

* upgrade to .NET 10 ([#112](https://github.com/intility/Intility.JsonApiToolkit/issues/112)) ([7e9bae9](https://github.com/intility/Intility.JsonApiToolkit/commit/7e9bae991b94971d9c7860bd2c68ca32214e8bf3))


### Bug Fixes

* code quality and fixes ([#116](https://github.com/intility/Intility.JsonApiToolkit/issues/116)) ([0f7af6b](https://github.com/intility/Intility.JsonApiToolkit/commit/0f7af6b5b01f743a2e23da73f63e72cd06120b7a))
* use LINQ `Select` instead of foreach loop in `EfIncludePathHelper` ([#115](https://github.com/intility/Intility.JsonApiToolkit/issues/115)) ([381d1b1](https://github.com/intility/Intility.JsonApiToolkit/commit/381d1b1e8c0219b813e76ccda7b8d514b875c0f5))


### Code Refactoring

* adopt C# 14 language features ([#114](https://github.com/intility/Intility.JsonApiToolkit/issues/114)) ([2b0169e](https://github.com/intility/Intility.JsonApiToolkit/commit/2b0169eaefc49395754bad34698276c28a250046))


### Documentation

* auto-generated docs for intility/Intility.JsonApiToolkit[#116](https://github.com/intility/Intility.JsonApiToolkit/issues/116) ([#117](https://github.com/intility/Intility.JsonApiToolkit/issues/117)) ([89f5cdf](https://github.com/intility/Intility.JsonApiToolkit/commit/89f5cdf540734b7cdae93ef4dfe2e6959da69fca))


### Build System

* **nuget:** Bump coverlet.collector from 8.0.1 to 10.0.0 ([#120](https://github.com/intility/Intility.JsonApiToolkit/issues/120)) ([8d489bd](https://github.com/intility/Intility.JsonApiToolkit/commit/8d489bdd2f11611cfde34ad0805c8480c7ae281f))
* **nuget:** Bump the microsoft group with 4 updates ([#119](https://github.com/intility/Intility.JsonApiToolkit/issues/119)) ([5c8f97e](https://github.com/intility/Intility.JsonApiToolkit/commit/5c8f97e1c1414f74d8c0c055c0215fb1b61df800))
* **nuget:** Bump the microsoft group with 5 updates ([#124](https://github.com/intility/Intility.JsonApiToolkit/issues/124)) ([f616e77](https://github.com/intility/Intility.JsonApiToolkit/commit/f616e77f50a7d42d49ccec13fe55c820840346d2))


### CI

* **actions:** bump github/codeql-action from 4.35.1 to 4.35.2 ([#118](https://github.com/intility/Intility.JsonApiToolkit/issues/118)) ([600e53b](https://github.com/intility/Intility.JsonApiToolkit/commit/600e53b902d75af633853fb318b49751813bd6ed))
* **actions:** Bump github/codeql-action from 4.35.2 to 4.35.3 ([#123](https://github.com/intility/Intility.JsonApiToolkit/issues/123)) ([ba623a5](https://github.com/intility/Intility.JsonApiToolkit/commit/ba623a517133f14719e6df33ecf555f920e38c64))
* **actions:** Bump googleapis/release-please-action from 4.4.1 to 5.0.0 ([#121](https://github.com/intility/Intility.JsonApiToolkit/issues/121)) ([973d5ad](https://github.com/intility/Intility.JsonApiToolkit/commit/973d5ade87eec86135f3a03f92f7744ec49c0d60))

## [1.8.1](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.8.0...v1.8.1) (2026-04-14)


### Bug Fixes

* **lockfile:** regenerate lock file with linux-musl-x64 RID section ([715745b](https://github.com/intility/Intility.JsonApiToolkit/commit/715745b9f90175e7425a6f03a960a8612140665f))


### Build System

* add NuGet lock file support for supply chain security ([6a2cd14](https://github.com/intility/Intility.JsonApiToolkit/commit/6a2cd14b15b87f7838031485e45da64bb340acc6))

## [1.8.0](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.7.3...v1.8.0) (2026-04-14)


### Features

* **projection:** add database-level column filtering ([#101](https://github.com/intility/Intility.JsonApiToolkit/issues/101)) ([3234779](https://github.com/intility/Intility.JsonApiToolkit/commit/3234779912a4b9d359c4f943b3ce03df2c519e37))

## [1.7.3](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.7.2...v1.7.3) (2026-04-07)


### Bug Fixes

* resolve all 36 open CodeQL code scanning alerts ([#102](https://github.com/intility/Intility.JsonApiToolkit/issues/102)) ([25cf2ef](https://github.com/intility/Intility.JsonApiToolkit/commit/25cf2ef8841e84341658c055fd911593e14e2636))


### Documentation

* add OpenAPI integration guide ([#99](https://github.com/intility/Intility.JsonApiToolkit/issues/99)) ([72c0ee1](https://github.com/intility/Intility.JsonApiToolkit/commit/72c0ee18c55088427d4fb54c5aa73ac6a65d9185))


### CI

* add Claude code review and auto-docs workflows ([3c9eba1](https://github.com/intility/Intility.JsonApiToolkit/commit/3c9eba1b757c59f23f0032ae53e73ab78962df6f))

## [1.7.2](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.7.1...v1.7.2) (2026-03-27)


### Documentation

* add MIT license ([#96](https://github.com/intility/Intility.JsonApiToolkit/issues/96)) ([20b7544](https://github.com/intility/Intility.JsonApiToolkit/commit/20b7544dbc68eb63e4d4ed21a1e311dfa0e4a2e9))

## [1.7.1](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.7.0...v1.7.1) (2026-03-24)


### Dependencies

* **actions:** bump actions/create-github-app-token from 2.2.1 to 3.0.0 ([#86](https://github.com/intility/Intility.JsonApiToolkit/issues/86)) ([e7bd739](https://github.com/intility/Intility.JsonApiToolkit/commit/e7bd7392b655e281373b5002af7ed047e361f9a3))
* **nuget:** Bump coverlet.collector from 6.0.2 to 8.0.1 ([#90](https://github.com/intility/Intility.JsonApiToolkit/issues/90)) ([c8f3243](https://github.com/intility/Intility.JsonApiToolkit/commit/c8f3243a922e2d647217584227c0119f52ef0874))
* **nuget:** Bump Intility.Logging.AspNetCore from 3.0.3 to 3.1.4 ([#89](https://github.com/intility/Intility.JsonApiToolkit/issues/89)) ([7634ef7](https://github.com/intility/Intility.JsonApiToolkit/commit/7634ef7d0539ab156176694f98188158de366082))
* **nuget:** Bump Microsoft.AspNetCore.JsonPatch from 9.0.2 to 10.0.5 ([#91](https://github.com/intility/Intility.JsonApiToolkit/issues/91)) ([fd94546](https://github.com/intility/Intility.JsonApiToolkit/commit/fd945469b75c9d5dd7da7a9ecaeaf658ade6274a))
* **nuget:** Bump Microsoft.Extensions.DependencyInjection.Abstractions from 9.0.13 to 10.0.5 ([#92](https://github.com/intility/Intility.JsonApiToolkit/issues/92)) ([a2f2d73](https://github.com/intility/Intility.JsonApiToolkit/commit/a2f2d7388d388e76c855939f966c19b0105a260b))
* **nuget:** Bump Microsoft.NET.Test.Sdk from 17.11.1 to 18.3.0 ([#93](https://github.com/intility/Intility.JsonApiToolkit/issues/93)) ([d4bf186](https://github.com/intility/Intility.JsonApiToolkit/commit/d4bf1864fda790367cc5026a39f361416d46568d))
* **nuget:** Bump the microsoft group with 8 updates ([#87](https://github.com/intility/Intility.JsonApiToolkit/issues/87)) ([e6ecca2](https://github.com/intility/Intility.JsonApiToolkit/commit/e6ecca2539b47375331225a3d43fc4585a147cea))
* **nuget:** Bump the testing group with 2 updates ([#88](https://github.com/intility/Intility.JsonApiToolkit/issues/88)) ([06329e6](https://github.com/intility/Intility.JsonApiToolkit/commit/06329e620dff7f70feb4a7d4d40dad8710983376))
* **nuget:** Bump xunit.runner.visualstudio from 2.8.2 to 3.1.5 ([#94](https://github.com/intility/Intility.JsonApiToolkit/issues/94)) ([5d7b81a](https://github.com/intility/Intility.JsonApiToolkit/commit/5d7b81adbc59aeb68f6befd2df873a061810fe06))

## [1.7.0](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.6.0...v1.7.0) (2026-02-10)


### Features

* implement sparse fieldsets (`fields[type]`) per JSON:API spec ([#82](https://github.com/intility/Intility.JsonApiToolkit/issues/82)) ([d03136b](https://github.com/intility/Intility.JsonApiToolkit/commit/d03136bb307ee3c1998bc5ac57e756c724e9eb44))


### Bug Fixes

* update editorconfig ([#84](https://github.com/intility/Intility.JsonApiToolkit/issues/84)) ([1931137](https://github.com/intility/Intility.JsonApiToolkit/commit/1931137bcd7f5d14ee77ffb3993d7087fbf5deeb))


### Dependencies

* **nuget:** Bump csharpier from 1.2.5 to 1.2.6 ([#81](https://github.com/intility/Intility.JsonApiToolkit/issues/81)) ([5f63735](https://github.com/intility/Intility.JsonApiToolkit/commit/5f6373589722810fb3d85e6ff8b7ca204766617d))

## [1.6.0](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.5.1...v1.6.0) (2026-01-25)


### Features

* add `BuildJsonApiQueryAsync` for custom query execution ([#79](https://github.com/intility/Intility.JsonApiToolkit/issues/79)) ([66a8a00](https://github.com/intility/Intility.JsonApiToolkit/commit/66a8a00b8580a789464b2d782b4a60c8ce7dbd71))

## [1.5.1](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.5.0...v1.5.1) (2026-01-25)


### Bug Fixes

* **pagination:** eliminate redundant sync COUNT query ([#77](https://github.com/intility/Intility.JsonApiToolkit/issues/77)) ([cd4d84f](https://github.com/intility/Intility.JsonApiToolkit/commit/cd4d84f6d4683c8a21c41300755ba9e978910c5e))

## [1.5.0](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.4.0...v1.5.0) (2026-01-24)


### Features

* complete Phase 3 with circular reference tests and documentation ([#75](https://github.com/intility/Intility.JsonApiToolkit/issues/75)) ([c09a0e1](https://github.com/intility/Intility.JsonApiToolkit/commit/c09a0e191ec0c74749c6d6164a09d7bc6122ed68))

## [1.4.0](https://github.com/intility/Intility.JsonApiToolkit/compare/v1.3.1...v1.4.0) (2026-01-24)


### Features

* add `JsonApiOptions` for configurable query limits ([#63](https://github.com/intility/Intility.JsonApiToolkit/issues/63)) ([eb6e886](https://github.com/intility/Intility.JsonApiToolkit/commit/eb6e8869901cf10266f96c47587041ba679dc593))
* add recursion depth guard for nested collection filters ([#66](https://github.com/intility/Intility.JsonApiToolkit/issues/66)) ([36e2c5a](https://github.com/intility/Intility.JsonApiToolkit/commit/36e2c5a75f99d57375ec121f7133ab98ac87b878))
* validate filter paths against `AllowedIncludes` ([#65](https://github.com/intility/Intility.JsonApiToolkit/issues/65)) ([df411fe](https://github.com/intility/Intility.JsonApiToolkit/commit/df411fe6b0da25b7dffae36303b7adf1d3b4b485))


### Documentation

* update documentation for v1.4.0 security features ([4d3df54](https://github.com/intility/Intility.JsonApiToolkit/commit/4d3df542630030e14ca27d6b48826e72cfa3e485))

## [1.3.1](https://github.com/intility/Intility.JsonApiToolkit/compare/Intility.JsonApiToolkit-v1.3.0...Intility.JsonApiToolkit-v1.3.1) (2026-01-24)


### Bug Fixes

* **ci:** read version from csproj instead of parsing tag ([a881cba](https://github.com/intility/Intility.JsonApiToolkit/commit/a881cba744df51cc6a419e9f06643aa054e0391b))

## [1.3.0](https://github.com/intility/Intility.JsonApiToolkit/compare/Intility.JsonApiToolkit-v1.2.5...Intility.JsonApiToolkit-v1.3.0) (2026-01-24)


### Features

* ✨ `AllowedIncludesAttribute` to whitelist allowed include paths ([6a26c29](https://github.com/intility/Intility.JsonApiToolkit/commit/6a26c29640c84374f5a85c4307934495d2b88ed7))
* ✨ `JsonApiOkAsync` ([d22466d](https://github.com/intility/Intility.JsonApiToolkit/commit/d22466d6f24cefcc32bd8800d0777791bbf66a6d))
* ✨ `JsonApiOkAsync` ([bc26940](https://github.com/intility/Intility.JsonApiToolkit/commit/bc2694061e4f29a7fccddfd3671b29ccc931da14))
* ✨ add filtering support for included resources ([4e81c99](https://github.com/intility/Intility.JsonApiToolkit/commit/4e81c99c31f75988dbf4469481d53b2d350ea914))
* ✨ add support for filtering in primary resource with included r… ([0b0bb87](https://github.com/intility/Intility.JsonApiToolkit/commit/0b0bb8724e73295c952563ebfd07d22eb534f47f))
* ✨ add support for filtering in primary resource with included relationships ([5c90d41](https://github.com/intility/Intility.JsonApiToolkit/commit/5c90d41c24192e9b22c64e8a159aab6ddc20cd41))
* ✨ add too many reqyests exeption ([94a810d](https://github.com/intility/Intility.JsonApiToolkit/commit/94a810d91d510fb61cdef896e437c433c1a3934e))
* ✨ Allow collections and json columns to be mapped ([6a096bc](https://github.com/intility/Intility.JsonApiToolkit/commit/6a096bc3bebf12e4c07d9721566b522af4761541))
* ✨ Code cleanup and standardization of error handling ([fec75f5](https://github.com/intility/Intility.JsonApiToolkit/commit/fec75f5f384592be4af0c58481c33a9ff59e7309))
* ✨ Enhance QueryHelpers with enum support and additional types ([4949c26](https://github.com/intility/Intility.JsonApiToolkit/commit/4949c26c53ef896ce818ded9bcea0b737bb69608))
* ✨ general-purpose exception class ([0cdf9a5](https://github.com/intility/Intility.JsonApiToolkit/commit/0cdf9a59379e7f13bc02e2028e0ad61db1b79d51))
* ✨ general-purpose exception class ([e222bb4](https://github.com/intility/Intility.JsonApiToolkit/commit/e222bb48909af8ca38e9059872bc4889c0ace502))
* ✨ Overall project cleanup ([c8c10f4](https://github.com/intility/Intility.JsonApiToolkit/commit/c8c10f4d2d6b58d6e88b3ae6ef6cb5a5769ff7b2))
* ✨ Remove IncludeAsAttribute and related logic ([a1593be](https://github.com/intility/Intility.JsonApiToolkit/commit/a1593be67867d2a8331e05529406c4b634a2ca48))
* ✨ Support complex JsonCols ([b744b8e](https://github.com/intility/Intility.JsonApiToolkit/commit/b744b8ea3848601ff5be79eaf0243b713917a1bc))
* 📚 add comprehensive debugging guide and enhance logging for better troubleshooting ([0ecc0cf](https://github.com/intility/Intility.JsonApiToolkit/commit/0ecc0cfe4b669b1eff7ed17311cbaab050a91673))
* 🚀 add ApplyFiltersOnly method for pre-aggregation filtering and add documentation on statistics and aggregations ([b9c6546](https://github.com/intility/Intility.JsonApiToolkit/commit/b9c65466fef8fb25f4c16ae283247043f9bc16d9))
* 🚀 enhance query processing with AsSingleQuery for pagination and add detailed logging for inclusion processing ([7824da9](https://github.com/intility/Intility.JsonApiToolkit/commit/7824da922c905bee096a759ff2813b1437392845))
* **errors:** add JsonApiErrorCodes and JsonApiErrors factory methods ([#60](https://github.com/intility/Intility.JsonApiToolkit/issues/60)) ([8531ad3](https://github.com/intility/Intility.JsonApiToolkit/commit/8531ad39acd3d7b1b64f5e7d4d79e63731752d01))
* **errors:** complete refactor Phase 1 with exception filter tests a… ([#61](https://github.com/intility/Intility.JsonApiToolkit/issues/61)) ([e5b50be](https://github.com/intility/Intility.JsonApiToolkit/commit/e5b50be0482b8565c5fc477efaf5bece82d3ec00))


### Bug Fixes

* :bug: single included resources are no longer ignored ([1e2e4b6](https://github.com/intility/Intility.JsonApiToolkit/commit/1e2e4b65227bb60599f816e1ccd0e320f1faf8b2))
* 🚑️ `[JsonIgnore]` not being respected ([af12b0b](https://github.com/intility/Intility.JsonApiToolkit/commit/af12b0b83edade9e033b67a9515b435e87a6d66e))
* 🚑️ adds support for filtering on included collection fields ([ee2eb19](https://github.com/intility/Intility.JsonApiToolkit/commit/ee2eb19489aa362c9290acd8206843b0ba20bf6d))
* 🚑️ adds support for filtering on included collection fields ([1194fd6](https://github.com/intility/Intility.JsonApiToolkit/commit/1194fd672578b22242a43e8dd3f16aefa74b11ed))
* 🚑️ adjust query processing order for filtered and regular includes to enhance EF Core compatibility ([8d21509](https://github.com/intility/Intility.JsonApiToolkit/commit/8d21509960ebb11aedd525e970caec12da1f9e4c))
* 🚑️ bracket nested filtering without the nessesary includes breaking main filtering ([e1e5785](https://github.com/intility/Intility.JsonApiToolkit/commit/e1e5785eebf4936a5ff8afe1243f85279059225a))
* 🚑️ correct version number in project file to match release version ([a0a51dd](https://github.com/intility/Intility.JsonApiToolkit/commit/a0a51ddaf865e8411b9cb1be6deddf4645aa82e8))
* 🚑️ error responses for forbidden includes did not include meta information ([9610878](https://github.com/intility/Intility.JsonApiToolkit/commit/961087876e339a2e8febf9ef3f88f1ef652c1894))
* 🚑️ filtering on includes not working on 2-level ([c658327](https://github.com/intility/Intility.JsonApiToolkit/commit/c658327d4ce1d875ea60e2621390851b634efbd7))
* 🚑️ Fixed the filtering issue for included resources. ([86cab81](https://github.com/intility/Intility.JsonApiToolkit/commit/86cab81f175892ecf75938d3a3fc8894c6c5400c))
* 🚑️ improve error messages for forbidden includes to clarify not found status ([07ea15e](https://github.com/intility/Intility.JsonApiToolkit/commit/07ea15ec70004eb8b37f847e6459bb24983d18f5))
* 🚑️ Initial working fix. Needs further testing and validation. ([0fa5628](https://github.com/intility/Intility.JsonApiToolkit/commit/0fa5628e71e1c9712550ab2f4cf714136ca8146d))
* 🚑️ JsonApiOk and JsonApiCreated methods not adding includes ([903eda3](https://github.com/intility/Intility.JsonApiToolkit/commit/903eda3de162e31dd4510bdcc7f0879629f59a52))
* 🚑️ refactor querying files and fix single resource relationship issues ([962d4d4](https://github.com/intility/Intility.JsonApiToolkit/commit/962d4d4a8a808ff46635456a926e4898e469bb15))
* 🚑️ reorder query processing to apply sorting before includes for better EF Core compatibility ([20bf0d9](https://github.com/intility/Intility.JsonApiToolkit/commit/20bf0d96a44b8b5e96129318fb5b6d8b07100abf))
* 🚑️ three level nested values and collection include filters ([7f9a336](https://github.com/intility/Intility.JsonApiToolkit/commit/7f9a336e2ebd8fbd4c539cb2c4293960dd172716))
* 🚑️ three level nested values and collection include filters ([044aaf0](https://github.com/intility/Intility.JsonApiToolkit/commit/044aaf0422cec41d56e7eade640903d2ab60e99d))
* 🚑️ use single query mode to prevent EF Core split query correlation issues with filtered includes ([ff48615](https://github.com/intility/Intility.JsonApiToolkit/commit/ff4861555414510011f0b04fd831ae353193cdbe))
* add defensive reflection checks with ReflectionMethodCache ([#57](https://github.com/intility/Intility.JsonApiToolkit/issues/57)) ([75eb978](https://github.com/intility/Intility.JsonApiToolkit/commit/75eb9784087d191baad5e03bcd165489eb7d7b5a))
* **mapping:** remove dead AddIncludedResourcesRecursive method ([#55](https://github.com/intility/Intility.JsonApiToolkit/issues/55)) ([bbc8c17](https://github.com/intility/Intility.JsonApiToolkit/commit/bbc8c17323fd2b4fff8dc42f37281d6eae760db1))
* **pagination:** guard against division by zero when Size is 0 ([#59](https://github.com/intility/Intility.JsonApiToolkit/issues/59)) ([0863dee](https://github.com/intility/Intility.JsonApiToolkit/commit/0863dee46fd0505d5431b816634e88f23706c5b5))
* **parsing:** guard unsafe string parsing in filter parsers ([#58](https://github.com/intility/Intility.JsonApiToolkit/issues/58)) ([9fb463d](https://github.com/intility/Intility.JsonApiToolkit/commit/9fb463d252bec6df7a31e43135ad3be0c2fe86cf))
* **security:** prevent log forging and add workflow permissions ([#51](https://github.com/intility/Intility.JsonApiToolkit/issues/51)) ([5fbbaba](https://github.com/intility/Intility.JsonApiToolkit/commit/5fbbaba6001a18577a4583ecd1c286879f8e4199))
* **security:** prevent log forging and update tooling ([#52](https://github.com/intility/Intility.JsonApiToolkit/issues/52)) ([52d73ce](https://github.com/intility/Intility.JsonApiToolkit/commit/52d73ce2efffd380fe2f2677ce0e79eb1188ac92))
* support JsonPropertyName attribute and fix many-to-many collecti… ([634abff](https://github.com/intility/Intility.JsonApiToolkit/commit/634abffd7c51878039e1ff696d6994f00d75a709))
* support JsonPropertyName attribute and fix many-to-many collection filtering ([6f1d961](https://github.com/intility/Intility.JsonApiToolkit/commit/6f1d961daadbf1bf74e9128ba3972bc3d6567bfe))


### Refactoring

* 🔨 follow ts-package renaming ([4cd1e7e](https://github.com/intility/Intility.JsonApiToolkit/commit/4cd1e7e6f29e394350077e21fcef4ecffba7a650))
* 🔨 optimize logging and add XML documentation ([8c14bc0](https://github.com/intility/Intility.JsonApiToolkit/commit/8c14bc0f97b42e0488e9768fe9a5b4bd06bf8a5f))
* 🔨 remove Microsoft.Identity.Abstractions package reference ([55933b7](https://github.com/intility/Intility.JsonApiToolkit/commit/55933b7e0cc6d3c7f8911acf2e2471e078bad819))
* 🔨 remove the OR max count ([65107d5](https://github.com/intility/Intility.JsonApiToolkit/commit/65107d570c2c83f2fb20dcd51b0b73c83b87c600))
* 🔨 remove the OR max count ([5a3aa87](https://github.com/intility/Intility.JsonApiToolkit/commit/5a3aa874b0dca67d80f5eb5c2452aeb7e8e4da2b))
* 🔨 Update JsonApiOk function and docs to align with what it actually does ([bfe7635](https://github.com/intility/Intility.JsonApiToolkit/commit/bfe76350efd945a5048b558a47d8f9082fdb1105))


### Documentation

* :memo: update stats docs ([549743c](https://github.com/intility/Intility.JsonApiToolkit/commit/549743c6210e04d45d1c6f21abb7bea203c4c333))
* 📜 add too many request exeption to docs ([872ae2a](https://github.com/intility/Intility.JsonApiToolkit/commit/872ae2a8af819d0c6d1665fda96ea3034ea76a7e))
* 📜 Clarify that filtering is only on main entity ([5ee3568](https://github.com/intility/Intility.JsonApiToolkit/commit/5ee3568ba331d7ce336fc99c98a97b0461eaa64b))
* 📜 Update Claude.md ([88502bb](https://github.com/intility/Intility.JsonApiToolkit/commit/88502bb00aeaa337afacfab6db59b2de01172225))
* 📜 update error message for forbidden includes to clarify not found status ([95ab6ce](https://github.com/intility/Intility.JsonApiToolkit/commit/95ab6ce161247701717e690e5a1d9f74242fc0c7))


### Dependencies

* **actions:** bump actions/checkout from 4 to 6 ([#47](https://github.com/intility/Intility.JsonApiToolkit/issues/47)) ([a16ab53](https://github.com/intility/Intility.JsonApiToolkit/commit/a16ab53f72fffc98cd9317681bc099e05e433f34))
* **actions:** bump actions/setup-dotnet from 4 to 5 ([#45](https://github.com/intility/Intility.JsonApiToolkit/issues/45)) ([db8c0d1](https://github.com/intility/Intility.JsonApiToolkit/commit/db8c0d1308a9abf84e37dcc35dd68205ddfafd54))
* **actions:** bump actions/upload-pages-artifact from 3 to 4 ([#44](https://github.com/intility/Intility.JsonApiToolkit/issues/44)) ([c5e35fb](https://github.com/intility/Intility.JsonApiToolkit/commit/c5e35fbfdf4e85669493f6e235c5615adf5dadc0))
* **actions:** bump github/codeql-action from 3 to 4 ([#46](https://github.com/intility/Intility.JsonApiToolkit/issues/46)) ([4bad70c](https://github.com/intility/Intility.JsonApiToolkit/commit/4bad70c94d835754974e95bf90c188bf6da5d046))
