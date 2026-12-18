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
using Wjybxx.BigCat.Fx;
using Wjybxx.Dson.Codec;
using Wjybxx.Dson.Types;

namespace Wjybxx.BigCat.Util
{
/// <summary>
/// 内置Codec支持
/// </summary>
public class BuiltinCodecs
{
    public class Fixed64Codec : IDsonCodec<Fixed64>
    {
        public void WriteObject(IDsonObjectWriter writer, Fixed64 inst, Type declaredType, SerializeFeatures features) {
            writer.WriteFxp64(Fxp64.FromRaw(inst.rawValue));
        }

        public Fixed64 ReadObject(IDsonObjectReader reader, Type declaredType, DeserializeFeatures features) {
            Fxp64 fxp64 = reader.ReadFxp64();
            return Fixed64.FromRaw(fxp64.rawValue);
        }
    }

    public class SstStringCodec : IDsonCodec<SstString>
    {
        public void WriteObject(IDsonObjectWriter writer, SstString inst, Type declaredType, SerializeFeatures features) {
            writer.WriteInt(inst.locationId);
        }

        public SstString ReadObject(IDsonObjectReader reader, Type declaredType, DeserializeFeatures features) {
            int locationId = reader.ReadInt();
            return new SstString(locationId);
        }
    }
}
}