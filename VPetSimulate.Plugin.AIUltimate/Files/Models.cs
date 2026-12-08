using System.Collections.Generic;
using System.Windows.Media.Media3D;

namespace VPetSimulator.Plugin.AIUltimate.Files
{
    public static class Models
    {

        public static List<string> GetAllCompany()
        {
            string lastcompany = string.Empty;
            List<string> allcompany = new List<string>();
            foreach (var item in List)
            {
                if (item.Company == lastcompany)
                {
                    continue;
                }
                lastcompany = item.Company;
                allcompany.Add(item.Company);
            }
            return allcompany;
        }
        public static readonly List<Model> List = new()
        {

            new Model { ModelName = "gpt-5", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 400000, MaxLen = 400000 },
            new Model { ModelName = "gpt-5-mini", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 400000, MaxLen = 400000 },
            new Model { ModelName = "gpt-5-nano", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "gpt-5-chat-latest", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 400000, MaxLen = 400000 },
            new Model { ModelName = "gpt-4.1", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 1047576, MaxLen = 1047576 },
            new Model { ModelName = "gpt-4.1-mini", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 1047576, MaxLen = 1047576 },
            new Model { ModelName = "gpt-4o", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "gpt-4o-2024-11-20", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "gpt-4o-2024-08-06", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "gpt-4o-mini", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "o1", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "o1-mini", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "o3", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "o3-mini", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "o4-mini", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "chatgpt-4o-latest", Company = "OpenAI", EndPoint = "https://api.openai.com/v1", ContentLen = 128000, MaxLen = 128000 },

            new Model { ModelName = "deepseek-v4-flash", Company = "DeepSeek", EndPoint = "https://api.deepseek.com", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "deepseek-v4-pro", Company = "DeepSeek", EndPoint = "https://api.deepseek.com", ContentLen = 128000, MaxLen = 128000 },

            new Model { ModelName = "kimi-k3", Company = "Moonshot", EndPoint = "https://api.moonshot.cn/v1", ContentLen = 256000, MaxLen = 256000 },
            new Model { ModelName = "kimi-k3.1-pro", Company = "Moonshot", EndPoint = "https://api.moonshot.cn/v1", ContentLen = 256000, MaxLen = 256000 },
            new Model { ModelName = "kimi-k2.7-code", Company = "Moonshot", EndPoint = "https://api.moonshot.cn/v1", ContentLen = 256000, MaxLen = 256000 },
            new Model { ModelName = "kimi-k2.6", Company = "Moonshot", EndPoint = "https://api.moonshot.cn/v1", ContentLen = 256000, MaxLen = 256000 },
            new Model { ModelName = "kimi-k2.5", Company = "Moonshot", EndPoint = "https://api.moonshot.cn/v1", ContentLen = 262144, MaxLen = 262144 },
            new Model { ModelName = "moonshot-v1-8k", Company = "Moonshot", EndPoint = "https://api.moonshot.cn/v1", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "moonshot-v1-32k", Company = "Moonshot", EndPoint = "https://api.moonshot.cn/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "moonshot-v1-128k", Company = "Moonshot", EndPoint = "https://api.moonshot.cn/v1", ContentLen = 131072, MaxLen = 131072 },
            new Model { ModelName = "moonshot-v1-256k", Company = "Moonshot", EndPoint = "https://api.moonshot.cn/v1", ContentLen = 262144, MaxLen = 262144 },

            new Model { ModelName = "glm-4-plus", Company = "BigModel", EndPoint = "https://open.bigmodel.cn/api/paas/v4", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "glm-4-air", Company = "BigModel", EndPoint = "https://open.bigmodel.cn/api/paas/v4", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "glm-4-flash", Company = "BigModel", EndPoint = "https://open.bigmodel.cn/api/paas/v4", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "glm-4-long", Company = "BigModel", EndPoint = "https://open.bigmodel.cn/api/paas/v4", ContentLen = 1000000, MaxLen = 1000000 },
            new Model { ModelName = "glm-4-airx", Company = "BigModel", EndPoint = "https://open.bigmodel.cn/api/paas/v4", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "glm-4-0520", Company = "BigModel", EndPoint = "https://open.bigmodel.cn/api/paas/v4", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "glm-4", Company = "BigModel", EndPoint = "https://open.bigmodel.cn/api/paas/v4", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "glm-3-turbo", Company = "BigModel", EndPoint = "https://open.bigmodel.cn/api/paas/v4", ContentLen = 128000, MaxLen = 128000 },

            new Model { ModelName = "doubao-seed-evolving", Company = "ByteDance", EndPoint = "https://ark.cn-beijing.volces.com/api/v3", ContentLen = 1024000, MaxLen = 1024000 },
            new Model { ModelName = "doubao-seed-2.1-pro-260628", Company = "ByteDance", EndPoint = "https://ark.cn-beijing.volces.com/api/v3", ContentLen = 256000, MaxLen = 256000 },
            new Model { ModelName = "doubao-seed-2.1-turbo-260628", Company = "ByteDance", EndPoint = "https://ark.cn-beijing.volces.com/api/v3", ContentLen = 256000, MaxLen = 256000 },

            new Model { ModelName = "qwen3-max", Company = "Aliyun", EndPoint = "https://dashscope.aliyuncs.com/compatible-mode/v1", ContentLen = 1000000, MaxLen = 1000000 },
            new Model { ModelName = "qwen-max", Company = "Aliyun", EndPoint = "https://dashscope.aliyuncs.com/compatible-mode/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "qwen-plus", Company = "Aliyun", EndPoint = "https://dashscope.aliyuncs.com/compatible-mode/v1", ContentLen = 131072, MaxLen = 131072 },
            new Model { ModelName = "qwen-turbo", Company = "Aliyun", EndPoint = "https://dashscope.aliyuncs.com/compatible-mode/v1", ContentLen = 1000000, MaxLen = 1000000 },
            new Model { ModelName = "qwen-long", Company = "Aliyun", EndPoint = "https://dashscope.aliyuncs.com/compatible-mode/v1", ContentLen = 10000000, MaxLen = 10000000 },

            new Model { ModelName = "ERNIE-4.0", Company = "Baidu", EndPoint = "https://qianfan.baidubce.com/v2", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "ERNIE-4.0-8K", Company = "Baidu", EndPoint = "https://qianfan.baidubce.com/v2", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "ERNIE-3.5", Company = "Baidu", EndPoint = "https://qianfan.baidubce.com/v2", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "ERNIE-Speed", Company = "Baidu", EndPoint = "https://qianfan.baidubce.com/v2", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "ERNIE-Lite", Company = "Baidu", EndPoint = "https://qianfan.baidubce.com/v2", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "ERNIE-Tiny", Company = "Baidu", EndPoint = "https://qianfan.baidubce.com/v2", ContentLen = 4096, MaxLen = 4096 },

            new Model { ModelName = "MiniMax-Text-01", Company = "MiniMax", EndPoint = "https://api.minimax.chat/v1", ContentLen = 1000192, MaxLen = 1000192 },
            new Model { ModelName = "abab6.5s-chat", Company = "MiniMax", EndPoint = "https://api.minimax.chat/v1", ContentLen = 245760, MaxLen = 245760 },
            new Model { ModelName = "abab6.5g", Company = "MiniMax", EndPoint = "https://api.minimax.chat/v1", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "abab6.5-chat", Company = "MiniMax", EndPoint = "https://api.minimax.chat/v1", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "MiniMax-M1", Company = "MiniMax", EndPoint = "https://api.minimax.chat/v1", ContentLen = 1000000, MaxLen = 1000000 },

            new Model { ModelName = "gemini-2.5-pro", Company = "Google", EndPoint = "https://generativelanguage.googleapis.com/v1beta/openai/", ContentLen = 1048576, MaxLen = 1048576 },
            new Model { ModelName = "gemini-2.5-flash", Company = "Google", EndPoint = "https://generativelanguage.googleapis.com/v1beta/openai/", ContentLen = 1048576, MaxLen = 1048576 },
            new Model { ModelName = "gemini-2.0-flash", Company = "Google", EndPoint = "https://generativelanguage.googleapis.com/v1beta/openai/", ContentLen = 1048576, MaxLen = 1048576 },
            new Model { ModelName = "gemini-2.0-flash-lite", Company = "Google", EndPoint = "https://generativelanguage.googleapis.com/v1beta/openai/", ContentLen = 1048576, MaxLen = 1048576 },
            new Model { ModelName = "gemini-1.5-pro", Company = "Google", EndPoint = "https://generativelanguage.googleapis.com/v1beta/openai/", ContentLen = 2097152, MaxLen = 2097152 },
            new Model { ModelName = "gemini-1.5-flash", Company = "Google", EndPoint = "https://generativelanguage.googleapis.com/v1beta/openai/", ContentLen = 1048576, MaxLen = 1048576 },
            new Model { ModelName = "gemini-1.5-flash-8b", Company = "Google", EndPoint = "https://generativelanguage.googleapis.com/v1beta/openai/", ContentLen = 1048576, MaxLen = 1048576 },
            new Model { ModelName = "gemini-1.0-pro", Company = "Google", EndPoint = "https://generativelanguage.googleapis.com/v1beta/openai/", ContentLen = 32768, MaxLen = 32768 },

            new Model { ModelName = "grok-4.20-reasoning", Company = "xAI", EndPoint = "https://api.x.ai/v1", ContentLen = 1000000, MaxLen = 1000000 },
            new Model { ModelName = "grok-4.20-non-reasoning", Company = "xAI", EndPoint = "https://api.x.ai/v1", ContentLen = 1000000, MaxLen = 1000000 },
            new Model { ModelName = "grok-4.20-multi-agent", Company = "xAI", EndPoint = "https://api.x.ai/v1", ContentLen = 1000000, MaxLen = 1000000 },
            new Model { ModelName = "grok-4.1-fast", Company = "xAI", EndPoint = "https://api.x.ai/v1", ContentLen = 2000000, MaxLen = 2000000 },
            new Model { ModelName = "grok-3", Company = "xAI", EndPoint = "https://api.x.ai/v1", ContentLen = 131072, MaxLen = 131072 },
            new Model { ModelName = "grok-2", Company = "xAI", EndPoint = "https://api.x.ai/v1", ContentLen = 131072, MaxLen = 131072 },
            new Model { ModelName = "grok-2-vision", Company = "xAI", EndPoint = "https://api.x.ai/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "grok-beta", Company = "xAI", EndPoint = "https://api.x.ai/v1", ContentLen = 131072, MaxLen = 131072 },
            new Model { ModelName = "grok-vision-beta", Company = "xAI", EndPoint = "https://api.x.ai/v1", ContentLen = 8192, MaxLen = 8192 },

            new Model { ModelName = "claude-sonnet-4-5", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "claude-opus-4-5", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "claude-haiku-4-5", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "claude-sonnet-4", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "claude-3-5-sonnet-20241022", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "claude-3-5-sonnet-20240620", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "claude-3-5-haiku-20241022", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "claude-3-opus-20240229", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "claude-3-sonnet-20240229", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "claude-3-haiku-20240307", Company = "Anthropic", EndPoint = "https://api.anthropic.com", ContentLen = 200000, MaxLen = 200000 },

            new Model { ModelName = "Llama-4-Maverick-17B-128E-Instruct-FP8", Company = "Meta", EndPoint = "https://api.llama.com/compat/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "Llama-4-Scout-17B-16E-Instruct-FP8", Company = "Meta", EndPoint = "https://api.llama.com/compat/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "Llama-3.3-70B-Instruct", Company = "Meta", EndPoint = "https://api.llama.com/compat/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "Llama-3.2-11B-Instruct", Company = "Meta", EndPoint = "https://api.llama.com/compat/v1", ContentLen = 128000, MaxLen = 128000 },

            new Model { ModelName = "mistral-large-latest", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "mistral-medium-latest", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "mistral-small-latest", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "codestral-latest", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 256000, MaxLen = 256000 },
            new Model { ModelName = "open-mistral-nemo", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "open-mistral-7b", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 32000, MaxLen = 32000 },
            new Model { ModelName = "open-mixtral-8x7b", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 32000, MaxLen = 32000 },
            new Model { ModelName = "open-mixtral-8x22b", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 64000, MaxLen = 64000 },
            new Model { ModelName = "pixtral-large-latest", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "pixtral-12b-2409", Company = "Mistral", EndPoint = "https://api.mistral.ai", ContentLen = 128000, MaxLen = 128000 },

            new Model { ModelName = "command-a-plus-05-2026", Company = "Cohere", EndPoint = "https://api.cohere.com/compatibility/v1", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "command-a-03-2025", Company = "Cohere", EndPoint = "https://api.cohere.com/compatibility/v1", ContentLen = 256000, MaxLen = 256000 },
            new Model { ModelName = "command-a-reasoning-08-2025", Company = "Cohere", EndPoint = "https://api.cohere.com/compatibility/v1", ContentLen = 256000, MaxLen = 256000 },
            new Model { ModelName = "command-a-translate-08-2025", Company = "Cohere", EndPoint = "https://api.cohere.com/compatibility/v1", ContentLen = 256000, MaxLen = 256000 },
            new Model { ModelName = "command-r-plus-08-2024", Company = "Cohere", EndPoint = "https://api.cohere.com/compatibility/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "command-r-08-2024", Company = "Cohere", EndPoint = "https://api.cohere.com/compatibility/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "command-r7b-12-2024", Company = "Cohere", EndPoint = "https://api.cohere.com/compatibility/v1", ContentLen = 128000, MaxLen = 128000 },

            new Model { ModelName = "llama-3.3-70b-versatile", Company = "Groq", EndPoint = "https://api.groq.com/openai/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "llama-3.1-8b-instant", Company = "Groq", EndPoint = "https://api.groq.com/openai/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "mixtral-8x7b-32768", Company = "Groq", EndPoint = "https://api.groq.com/openai/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "gemma2-9b-it", Company = "Groq", EndPoint = "https://api.groq.com/openai/v1", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "llama-guard-3-8b", Company = "Groq", EndPoint = "https://api.groq.com/openai/v1", ContentLen = 8192, MaxLen = 8192 },

            new Model { ModelName = "sonar", Company = "Perplexity", EndPoint = "https://api.perplexity.ai", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "sonar-pro", Company = "Perplexity", EndPoint = "https://api.perplexity.ai", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "sonar-reasoning", Company = "Perplexity", EndPoint = "https://api.perplexity.ai", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "sonar-reasoning-pro", Company = "Perplexity", EndPoint = "https://api.perplexity.ai", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "sonar-deep-research", Company = "Perplexity", EndPoint = "https://api.perplexity.ai", ContentLen = 128000, MaxLen = 128000 },

            new Model { ModelName = "yi-large", Company = "01.AI", EndPoint = "https://api.lingyiwanwu.com/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "yi-large-turbo", Company = "01.AI", EndPoint = "https://api.lingyiwanwu.com/v1", ContentLen = 16384, MaxLen = 16384 },
            new Model { ModelName = "yi-medium", Company = "01.AI", EndPoint = "https://api.lingyiwanwu.com/v1", ContentLen = 16384, MaxLen = 16384 },
            new Model { ModelName = "yi-medium-200k", Company = "01.AI", EndPoint = "https://api.lingyiwanwu.com/v1", ContentLen = 200000, MaxLen = 200000 },
            new Model { ModelName = "yi-spark", Company = "01.AI", EndPoint = "https://api.lingyiwanwu.com/v1", ContentLen = 16384, MaxLen = 16384 },

            new Model { ModelName = "step-1-8k", Company = "StepFun", EndPoint = "https://api.stepfun.com/v1", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "step-1-32k", Company = "StepFun", EndPoint = "https://api.stepfun.com/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "step-1-256k", Company = "StepFun", EndPoint = "https://api.stepfun.com/v1", ContentLen = 262144, MaxLen = 262144 },
            new Model { ModelName = "step-2-16k", Company = "StepFun", EndPoint = "https://api.stepfun.com/v1", ContentLen = 16384, MaxLen = 16384 },
            new Model { ModelName = "step-2-mini", Company = "StepFun", EndPoint = "https://api.stepfun.com/v1", ContentLen = 16384, MaxLen = 16384 },
            new Model { ModelName = "step-1v-8k", Company = "StepFun", EndPoint = "https://api.stepfun.com/v1", ContentLen = 8192, MaxLen = 8192 },

            new Model { ModelName = "hunyuan-pro", Company = "Tencent", EndPoint = "https://api.hunyuan.cloud.tencent.com/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "hunyuan-standard", Company = "Tencent", EndPoint = "https://api.hunyuan.cloud.tencent.com/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "hunyuan-standard-256K", Company = "Tencent", EndPoint = "https://api.hunyuan.cloud.tencent.com/v1", ContentLen = 262144, MaxLen = 262144 },
            new Model { ModelName = "hunyuan-lite", Company = "Tencent", EndPoint = "https://api.hunyuan.cloud.tencent.com/v1", ContentLen = 32768, MaxLen = 32768 },

            new Model { ModelName = "4.0Ultra", Company = "iFlytek", EndPoint = "https://spark-api-open.xf-yun.com/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "generalv3.5", Company = "iFlytek", EndPoint = "https://spark-api-open.xf-yun.com/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "max-32k", Company = "iFlytek", EndPoint = "https://spark-api-open.xf-yun.com/v1", ContentLen = 32768, MaxLen = 32768 },
            new Model { ModelName = "generalv3", Company = "iFlytek", EndPoint = "https://spark-api-open.xf-yun.com/v1", ContentLen = 8192, MaxLen = 8192 },
            new Model { ModelName = "pro-128k", Company = "iFlytek", EndPoint = "https://spark-api-open.xf-yun.com/v1", ContentLen = 128000, MaxLen = 128000 },
            new Model { ModelName = "lite", Company = "iFlytek", EndPoint = "https://spark-api-open.xf-yun.com/v1", ContentLen = 8192, MaxLen = 8192 },

            new Model { ModelName = "SenseNova-V6", Company = "SenseTime", EndPoint = "https://api.sensenova.cn/compatible-mode/v1", ContentLen = 256000, MaxLen = 256000 },
        };
    }
}