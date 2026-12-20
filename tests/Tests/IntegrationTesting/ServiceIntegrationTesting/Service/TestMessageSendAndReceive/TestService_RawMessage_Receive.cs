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


using Proxar.ServiceCore;

namespace ServiceIntegrationTesting;


public partial class TestService_RawMessage_Receive : ServiceBase
{
    private int PlayerScoreArgsReceive(PlayerScore args1) =>
        args1.TotalScore();

    [ServiceMethod]
    [ServiceMethodAction(true)]
    private int RawPlayerScoreArgsReceive(PlayerScore args1) => PlayerScoreArgsReceive(args1);

    [ServiceMethod]
    [ServiceMethodAction(false, true)]
    private int Queue0PlayerScoreArgsReceive(PlayerScore args1) => PlayerScoreArgsReceive(args1);

    [ServiceMethod]
    [ServiceMethodAction(true, true)]
    private int RawQueue0PlayerScoreArgsReceive(PlayerScore args1) => PlayerScoreArgsReceive(args1);
}
