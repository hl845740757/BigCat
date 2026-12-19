#region LICENSE

// Copyright 2026 wjybxx(845740757@qq.com)
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

#endregion

using System;
using System.Collections.Generic;
using Wjybxx.BigCatTool.Excel;
using static Wjybxx.BigCatTool.Generator.Excel.ExcelConstants;

namespace Wjybxx.BigCatTool.Generator.Excel
{
/// <summary>
/// 校验子类型表重复声明的继承字段。读表后、修改表头前执行。
/// </summary>
public sealed class SheetInheritanceValidator : ISheetProcessor
{
    private readonly SheetRepository _repository;

    public SheetInheritanceValidator(SheetRepository repository) {
        _repository = repository;
    }

    public void Execute() {
        List<string> errors = new();
        foreach (Sheet sheet in _repository.GetSortedSheets()) {
            if (!sheet.IsNormalSheet || !IsSubTypeSheet(GetMergedSheetName(sheet.sheetName))) {
                continue;
            }
            Sheet baseSheet = GetBaseSheet(_repository, sheet.sheetName);
            foreach (Header header in sheet.headers.Values) {
                if (IsListOrMapElement(header.name)) {
                    continue;
                }
                Header? baseHeader = baseSheet.GetHeader(header.name);
                if (baseHeader == null) {
                    continue;
                }
                if (header.type != baseHeader.type) {
                    errors.Add($"Inherited field '{header.name}' has different types: "
                               + $"{sheet.fileName}/{sheet.sheetName} '{header.type}', "
                               + $"{baseSheet.fileName}/{baseSheet.sheetName} '{baseHeader.type}'.");
                }
                if (header.options != baseHeader.options) {
                    errors.Add($"Inherited field '{header.name}' has different options: "
                               + $"{sheet.fileName}/{sheet.sheetName} '{header.options}', "
                               + $"{baseSheet.fileName}/{baseSheet.sheetName} '{baseHeader.options}'.");
                }
            }
        }
        if (errors.Count > 0) {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
    }
}
}
