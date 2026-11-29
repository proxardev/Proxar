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


using Microsoft.CodeAnalysis;
using System;

namespace Analyzer
{

    public static class ServiceHelper
    {
        public static INamedTypeSymbol GetNamedTypeSymbol<T>(Compilation compilation)
        {
            return GetNamedTypeSymbol(compilation, typeof(T));
        }

        public static INamedTypeSymbol GetNamedTypeSymbol(Compilation compilation, Type type)
        {
            return compilation.GetTypeByMetadataName(type.FullName);
        }

        public static string ToFileName(this string self)
        {
            return self.Replace('<', '_').Replace('>', '_').Replace(" ", "");
        }
    }
}