/*
 * Copyright 2026 Proxar
 * SPDX-License-Identifier: Apache-2.0
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 * 
 *     http://www.apache.org/licenses/LICENSE-2.0
 * 
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace Proxar.Abstractions.Service
{
    internal static class ServiceConst
    {
        #region 协议号 范围定义        
        /// <summary>
        /// The minimum reserved proto
        /// </summary>
        public const int MinReservedProto = 900;
        /// <summary>
        /// The maximum reserved proto
        /// </summary>
        public const int MaxReservedProto = 999;
        /// <summary>
        /// The minimum service proto identifier
        /// </summary>
        public const int MinServiceProto = 1;
        /// <summary>
        /// The automatic proto start
        /// </summary>
        public const int AutoServiceProtoStart = 1 << 10;
        /// <summary>
        /// The automatic service proto end
        /// </summary>
        public const int AutoServiceProtoEnd = 1 << 17;
        /// <summary>
        /// The appoint service proto start
        /// </summary>
        public const int AppointServiceProtoStart = MinServiceProto;
        /// <summary>
        /// The appoint service proto end
        /// </summary>
        public const int AppointServiceProtoEnd = MinReservedProto - 1;
        #endregion

        #region 外部代理id 范围定义
        public const int MinProxyId = 1;
        public const int MaxProxyId = 1 << 16;
        public const int AppointProxyIdStart = MinProxyId;
        public const int AppointProxyIdEnd = (1 << 10) - 1;
        public const int AutoProxyIdStart = AppointProxyIdEnd + 1;
        public const int AutoProxyIdEnd = MaxProxyId;
        #endregion

        #region 知名服务 序列号范围定义
        // 知名服务 序列号范围定义
        public const int MinKnownServiceSequenceId = 1;
        public const int MaxKnownServiceSequenceId = 1 << 16;


        /// <summary>框架层固定知名服务序列号范围，包含 1 到 255。</summary>
        public const int FrameworkKnownServiceSequenceIdStart = MinKnownServiceSequenceId;
        public const int FrameworkKnownServiceSequenceIdEnd = (1 << 8) - 1;

        /// <summary>业务层固定知名服务序列号范围，包含 256 到 1023。</summary>
        public const int BusinessKnownServiceSequenceIdStart = 1 << 8;
        public const int BusinessKnownServiceSequenceIdEnd = (1 << 10) - 1;

        public const int AutoKnownServiceSequenceIdStart = 1 << 10;
        public const int AutoKnownServiceSequenceIdEnd = MaxKnownServiceSequenceId;
        #endregion
    }

}
