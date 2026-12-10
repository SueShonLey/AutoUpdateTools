
using FreeSql;
using System.ComponentModel.DataAnnotations;
using DataType = FreeSql.DataType;


namespace AutoUpdateTools.Crud
{

    public class EasyCrud
    {
        private readonly IFreeSql _freesql;
        private readonly string defualtDB_MS = "Data Source=localhost;Initial Catalog=master;Integrated Security=True;TrustServerCertificate=True";
        private readonly string defualtDB_SQLite = "Data Source={0}; Pooling=true;Min Pool Size=100";
        private readonly EnumPrint _printType;

        /// <summary>
        /// 设置FreeSql实例
        /// 示例字符串：
        /// Data Source = localhost; User Id = sa; Password= 密码;Initial Catalog = master; TrustServerCertificate=True;
        /// Data Source=localhost;Initial Catalog=master;Integrated Security=True;TrustServerCertificate=True
        /// Data Source = localhost; Port=3306;User ID = root; Password= 密码; Initial Catalog = master;
        /// </summary>
        public EasyCrud(FreeSql.DataType type = FreeSql.DataType.SqlServer, string conn = "", string InitializeSQL = "", EnumPrint printType = EnumPrint.All)
        {
            _printType = printType;
            if (string.IsNullOrEmpty(conn))
            {
                if (type == FreeSql.DataType.SqlServer)
                {
                    conn = defualtDB_MS;
                }
                else if (type == FreeSql.DataType.Sqlite)
                {
                    string db = "base.db";
                    conn = string.Format(defualtDB_SQLite, db);
                    // 检查数据库文件是否存在，如果不存在，则创建一个空的数据库文件
                    if (!File.Exists(db))
                    {
                        // 创建一个空的 SQLite 数据库文件
                        SQLitePCL.Batteries.Init();
                        /*
                            若是NET8，需要安装nuget：FreeSql.Provider.SqliteCore、SQLitePCLRaw.bundle_e_sqlite3
                            并且创建文件语句要替换为下面这句
                            Batteries.Init();

                            若是旧版，创建db用下面这个方法：
                            SQLiteConnection.CreateFile(db);
                         */
                        SetTips($"数据库文件 '{db}' 不存在，已创建。");
                    }
                    else
                    {
                        SetTips($"数据库文件 '{db}' 已存在。");
                    }
                }
                else
                {
                    throw new Exception("请先设置连接字符串！");
                }
            }
            _freesql = new FreeSqlBuilder()
                              .UseConnectionString(type, conn)//数据库字符串设置
                              .UseNoneCommandParameter(true)//无参化
                              .UseQuoteSqlName(false)//不使用[] ``这些符号
                              .UseMonitorCommand(cmd =>
                              {
                                  SetTips($"【SQL】{cmd.CommandText.Trim()}"); // 打印 SQL
                                  cmd.CommandTimeout = 100000; // 设置命令超时时间
                              })
                              .Build();
            _freesql.Aop.CommandAfter += (s, e) =>
            {
                if (e.Exception != null)
                {
                    //做一些日志记录的操作。
                    SetTips($"【报错】:{e.Exception.Message}\r\n");
                }
                SetTips($"【时间】{DateTime.Now}\n【耗时】{e.ElapsedMilliseconds}ms\r\n");
            };
            if (!string.IsNullOrEmpty(InitializeSQL))//初始化sql
            {
                _freesql.Ado.ExecuteNonQuery(InitializeSQL);
            }
            SetTips("\n---------------------------------\n");
        }

        /// <summary>
        /// 设置输出
        /// </summary>
        private void SetTips(string data)
        {
            switch (_printType)
            {
                case EnumPrint.OnlyConsoleOnly:
                    Console.WriteLine(data);
                    break;
                case EnumPrint.OnlyDebug:
                    System.Diagnostics.Debug.WriteLine(data);
                    break;
                case EnumPrint.All:
                    Console.WriteLine(data);
                    System.Diagnostics.Debug.WriteLine(data);
                    break;
                case EnumPrint.None:
                    break;
                default:
                    break;
            }

        }

        /// <summary>
        /// 获取FreeSql实例
        /// </summary>
        public IFreeSql GetFreeSql()
        {
            if (_freesql == null)
            {
                throw new InvalidOperationException("FreeSql instance has not been set.");
            }
            return _freesql;
        }

        /// <summary>
        /// 获取表的字段信息
        /// </summary>
        public List<EasyCsProperty> ChangeCsType(string TableName)
        {
            List<EasyCsProperty> result = new List<EasyCsProperty>();
            List<FreeSql.DatabaseModel.DbColumnInfo> list = _freesql.DbFirst.GetTableByName(TableName).Columns.OrderBy(x => x.Position).ToList();
            foreach (var item in list.OrderBy(x => x.Position))
            {
                EasyCsProperty en = new EasyCsProperty();
                en.Name = item.Name;
                en.Comment = item.Comment;
                en.CsDefaultValue = item.DefaultValue;
                en.DefaultValue = item.DefaultValue;
                en.IsNullable = item.IsNullable;
                en.IsIdentity = item.IsIdentity;
                en.IsPrimaryKey = item.IsPrimary;
                var cstype = item.CsType.Name.ToString().ToLower();
                var random = new Random();
                var rnum = random.Next(0, 9999);

                if (cstype.Equals("string"))
                {
                    en.CsDefaultValue = item.MaxLength <= 10 ? $"\"默认值\"" : $"\"默认值数据{rnum}\"";
                    en.DefaultValue = "测试";
                    en.CsType = "string";
                }

                else if (cstype.StartsWith("int") || cstype.StartsWith("byte"))
                {
                    en.CsDefaultValue = rnum.ToString();
                    en.DefaultValue = rnum.ToString();
                    en.CsType = "int" + $"{(item.IsNullable ? "?" : "")}";
                }
                else if (cstype.StartsWith("decimal") || cstype.StartsWith("double") || cstype.StartsWith("single"))
                {
                    en.CsDefaultValue = rnum.ToString();
                    en.DefaultValue = rnum.ToString();
                    en.CsType = "decimal" + $"{(item.IsNullable ? "?" : "")}";
                }
                else if (cstype.Equals("datetime"))
                {
                    en.CsDefaultValue = "DateTime.Now"; //  今天日期
                    en.DefaultValue = DateTime.Now.Date.ToString(); //  今天日期
                    en.CsType = "DateTime" + $"{(item.IsNullable ? "?" : "")}";
                }
                else if (cstype.Equals("boolean"))
                {
                    en.CsDefaultValue = (random.Next(0, 2) == 1).ToString(); // 随机布尔值
                    en.DefaultValue = random.Next(0, 1).ToString(); // 随机0 1
                    en.CsType = "bool";
                }
                else
                {
                    en.CsDefaultValue = "未知";
                    en.DefaultValue = "未知";
                    en.CsType = item.CsType.Name.ToLower();
                }
                en.Property = $"public {en.CsType} {en.Name} {{ get; set; }}";
                result.Add(en);
            }
            return result;
        }

        public class EasyCsProperty
        {
            /// <summary>
            /// 字段名称（例如Id）
            /// </summary>
            public string Name { get; set; }
            /// <summary>
            /// Cs默认值（例如DateTime.Now true/false）
            /// </summary>
            public string CsDefaultValue { get; set; }
            /// <summary>
            /// 数据库默认值（例如'2027-01-01' 1/0）
            /// </summary>
            public string DefaultValue { get; set; }
            /// <summary>
            /// cs类型（例如int?）
            /// </summary>
            public string CsType { get; set; }
            /// <summary>
            /// 字段注释
            /// </summary>
            public string Comment { get; set; }
            /// <summary>
            /// 字段是否可空
            /// </summary>
            public bool IsNullable { get; set; }
            /// <summary>
            /// 是否主键
            /// </summary>
            public bool IsPrimaryKey { get; set; }
            /// <summary>
            /// 是否自增
            /// </summary>
            public bool IsIdentity { get; set; }
            /// <summary>
            /// 属性模板（例如 public int Id { get; set; } ）
            /// </summary>
            public string Property { get; set; }

        }


        #region 同步版
        /// <summary>
        /// 随机获取数据
        /// </summary>
        public List<T> RandomTake<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp, int takeCount = 1) where T : class
        {
            var list = GetFreeSql()
                        .Select<T>()
                        .Where(exp)
                        .OrderBy(x => Guid.NewGuid())
                        .Take(takeCount)
                        .ToList();
            return list;
        }

        /// <summary>
        /// 判断表是否存在
        /// </summary>
        public bool IsExistTable(string tableName)
        {
            return GetFreeSql().DbFirst.ExistsTable(tableName);
        }

        /// <summary>
        /// 获取所有表信息
        /// </summary>
        /// <returns></returns>
        public List<FreeSql.DatabaseModel.DbTableInfo> GetAllTables()
        {
            return GetFreeSql().DbFirst.GetTablesByDatabase();
        }

        /// <summary>
        /// 测试是否正常连接
        /// </summary>
        public bool TryConnect()
        {
            var fsql = GetFreeSql();
            return fsql.Ado.ExecuteConnectTest();
        }

        /// <summary>
        /// Ado执行指定sql
        /// (若出现Unsupported command(COM_RESET_CONNECTION)报错，连接字符串加上：Pooling=false;)
        /// </summary>
        /// <param name="sql"></param>
        /// <returns></returns>
        public bool ExecuteNonQuery(string sql)
        {
            var fsql = GetFreeSql();
            return fsql.Ado.ExecuteNonQuery(sql) != 0;
        }

        /// <summary>
        /// Ado查询返回指定实体
        /// </summary>
        /// <param name="sql"></param>
        /// <returns></returns>
        public List<T> AdoQuery<T>(string sql)
        {
            var fsql = GetFreeSql();
            return fsql.Ado.Query<T>(sql);
        }

        /// <summary>
        /// Ado查询返回指定实体
        /// </summary>
        /// <param name="sql"></param>
        /// <returns></returns>
        public System.Data.DataTable AdoQueryDataTable<T>(string sql)
        {
            var fsql = GetFreeSql();
            return fsql.Select<object>().WithSql(sql).ToDataTable();
        }

        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键）
        /// </summary>
        public bool Insert<T>(T entity) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Insert(entity).ExecuteAffrows() != 0;
        }

        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键，返回自增的Id，注意特性需要标注自增）
        /// </summary>
        public int InsertOutIdentity<T>(T entity) where T : class
        {
            var fsql = GetFreeSql();
            return Convert.ToInt32(fsql.Insert(entity).ExecuteIdentity());
        }

        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键）
        /// </summary>
        public bool Insert<T>(List<T> enList) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Insert(enList).ExecuteAffrows() != 0;
        }


        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键，忽略指定列）
        /// </summary>
        /*
            .IgnoreColumns(a => a.CreateTime)
            .IgnoreColumns(a => new { a.Title, a.CreateTime })
         */
        public bool InsertAndIgnore<T>(T entity, System.Linq.Expressions.Expression<Func<T, object>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Insert(entity).IgnoreColumns(exp).ExecuteAffrows() != 0;
        }

        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键，忽略指定列）
        /// </summary>
        /*
            .IgnoreColumns(a => a.CreateTime)
            .IgnoreColumns(a => new { a.Title, a.CreateTime })
         */
        public bool InsertAndIgnore<T>(List<T> enList, System.Linq.Expressions.Expression<Func<T, object>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Insert(enList).IgnoreColumns(exp).ExecuteAffrows() != 0;
        }

        /// <summary>
        /// 更新数据（更新依据：实体特性标注的主键）
        /// </summary>
        public bool Update<T>(T entity) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Update<T>().SetSource(entity).ExecuteAffrows() != 0;
        }

        /// <summary>
        /// 更新数据（更新依据：实体特性标注的主键）
        /// </summary>
        public bool Update<T>(List<T> enList) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Update<T>().SetSource(enList).ExecuteAffrows() != 0;
        }



        /// <summary>
        /// 删除数据（删除依据：实体特性标注的主键）
        /// </summary>
        public bool Delete<T>(T entity) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Delete<T>(entity).ExecuteAffrows() != 0;
        }

        /// <summary>
        /// 删除数据（删除依据：实体特性标注的主键）
        /// </summary>
        public bool Delete<T>(List<T> enList) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Delete<T>(enList).ExecuteAffrows() != 0;
        }

        /// <summary>
        /// 删除数据（删除依据：表达式）
        /// </summary>
        public bool DeleteByExp<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp) where T : class
        {
            var fsql = GetFreeSql();
            var effCount = fsql.Delete<T>().Where(exp).ExecuteAffrows();
            return effCount != 0;
        }

        /// <summary>
        /// 删除全表数据
        /// </summary>
        public bool TruncateTable<T>() where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Delete<T>().Where(x => true).ExecuteAffrows() != 0;
        }

        /// <summary>
        /// 查询数据（查询依据：表达式）
        /// </summary>
        public List<T> GetList<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp = null) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Select<T>().WhereIf(exp != null, exp).ToList();
        }

        /// <summary>
        /// 查询数据（查询依据：表达式）
        /// </summary>
        public System.Data.DataTable GetDataTable<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp = null) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Select<object>().WithSql(fsql.Select<T>().WhereIf(exp != null, exp).ToSql()).ToDataTable();
        }

        /// <summary>
        /// 查询分页数据（查询依据：表达式）
        /// </summary>
        public (List<T> List, int TotalCount) GetPageList<T>(EasyPageInput<T> input) where T : class
        {
            if (input.orderBy == null)
            {
                throw new Exception("分页必须排序！");
            }
            var fsql = GetFreeSql();
            var dataList = fsql.Select<T>()
                        .WhereIf(input.where != null, input.where)
                        .OrderBy(input.orderBy)
                        .Page(input.PageIndex, input.PageSize)
                        .Count(out var TotalCount)
                        .ToList();
            return (List: dataList, TotalCount: Convert.ToInt32(TotalCount));
        }

        /// <summary>
        /// 查询第一条数据（查询依据：表达式）
        /// </summary>
        public T FirstOrDefault<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Select<T>().Where(exp).ToOne();
        }

        /// <summary>
        /// 查询是否存在数据（查询依据：表达式）
        /// </summary>
        public bool Any<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Select<T>().Any(exp);
        }

        /// <summary>
        /// 查询数据条数（查询依据：表达式）
        /// </summary>
        public int Count<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp = null) where T : class
        {
            var fsql = GetFreeSql();
            var totals = fsql.Select<T>().WhereIf(exp != null, exp).Count();
            return Convert.ToInt32(totals);
        }

        /// <summary>
        /// 查表返回单列(入参1：字段，入参2：条件)
        /// </summary>
        public List<V> GetSingleList<T, V>(System.Linq.Expressions.Expression<Func<T, V>> method1, System.Linq.Expressions.Expression<Func<T, bool>> method2 = null) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Select<T>().WhereIf(method2 != null, method2).ToList<V>(method1);
        }

        /// <summary>
        /// 保存实体（保存依据：根据实体特性配置的主键，先删后插）
        /// </summary>
        public bool Save<T>(T entity) where T : class
        {
            Delete(entity);
            return Insert(entity);
        }

        /// <summary>
        /// 保存实体（保存依据：根据实体特性配置的主键，先删后插）
        /// </summary>
        public bool BatchSave<T>(List<T> enlist) where T : class
        {
            Delete(enlist);
            return Insert(enlist);
        }





        /// <summary>
        /// 【更新字段+更新值、更新条件】单字段单条件更新
        /// （update set age = 10 where id = 1)
        /// </summary>
        public bool UpdateSetWhere<T>(System.Linq.Expressions.Expression<Func<T, object>> exp, object value, System.Linq.Expressions.Expression<Func<T, bool>> expWhere) where T : class
        {
            var fsql = GetFreeSql();
            var res = fsql.Update<T>()
                                .Set(exp, value)
                                .Where(expWhere)
                                .ExecuteAffrows() != 0;
            return res;
        }

        /// <summary>
        /// 【更新字段+更新值、更新条件】多字段单条件更新
        /// （update set age = 10,Name='小明' where id = 1)
        /// </summary>
        public bool UpdateSetMoreWhere<T>(List<(System.Linq.Expressions.Expression<Func<T, object>> exp, object value)> inputList, System.Linq.Expressions.Expression<Func<T, bool>> expWhere) where T : class
        {
            var fsql = GetFreeSql();
            var update = fsql.Update<T>();
            inputList.ToList().ForEach(item => update.Set(item.exp, item.value));//构造Set条件
            var res = update.Where(expWhere).ExecuteAffrows() != 0;
            return res;
        }

        /// <summary>
        /// 【更新列表、更新字段、更新主键（可不传）】多字段多条件更新
        /// （update set age = 10,Name='小明' where id = 1 and pid = 10;
        ///     update set age = 11,Name='小红' where id = 2 and pid = 20;)
        /// </summary>
        /// <param name="enList">数据</param>
        /// <param name="cols">字段</param>
        /// <param name="keys">指定更新的键（不传则默认根据IsPrimary特性标注的字段作更新）</param>
        /// <returns></returns>
        public bool UpdateOnlyColumns<T>(List<T> enList, System.Linq.Expressions.Expression<Func<T, object>> cols, System.Linq.Expressions.Expression<Func<T, object>>? keys = null) where T : class
        {
            /*
             示例：
             fsql.Update<Student>().SetSource(enList,x=>new { x.id,x.pid })
                                  .UpdateColumns(x => new { x.age ,x.pid})
                                  .ExecuteAffrows() != 0;
             */
            var fsql = GetFreeSql();
            var update = fsql.Update<T>();
            if (keys == null)
            {
                return update.SetSource(enList)
                            .UpdateColumns(cols)
                            .ExecuteAffrows() != 0;
            }
            return update.SetSource(enList, keys)
                        .UpdateColumns(cols)
                        .ExecuteAffrows() != 0;
        }

        /// <summary>
        /// 获取单字段最大值，返回object类型
        /// </summary>
        public object Max<T>(System.Linq.Expressions.Expression<Func<T, object>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Select<T>().Max(exp);
        }

        /// <summary>
        /// 获取单字段最小值，返回object类型
        /// </summary>
        public object Min<T>(System.Linq.Expressions.Expression<Func<T, object>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return fsql.Select<T>().Min(exp);
        }
        #endregion

        #region 异步版
        /// <summary>
        /// 随机获取数据
        /// </summary>
        public async Task<List<T>> RandomTakeAsync<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp, int takeCount = 1) where T : class
        {
            var list = await GetFreeSql()
                        .Select<T>()
                        .Where(exp)
                        .OrderBy(x => Guid.NewGuid())
                        .Take(takeCount)
                        .ToListAsync();
            return list;
        }

        /// <summary>
        /// 测试是否正常连接
        /// </summary>
        public async Task<bool> TryConnectAsync()
        {
            var fsql = GetFreeSql();
            return await fsql.Ado.ExecuteConnectTestAsync();
        }

        /// <summary>
        /// Ado执行指定sql - 异步版
        /// (若出现Unsupported command(COM_RESET_CONNECTION)报错，连接字符串加上：Pooling=false;)
        /// </summary>
        /// <param name="sql"></param>
        /// <returns></returns>
        public async Task<bool> ExecuteNonQueryAsync(string sql)
        {
            var fsql = GetFreeSql();
            return await fsql.Ado.ExecuteNonQueryAsync(sql) != 0;
        }

        /// <summary>
        /// Ado查询返回指定实体 - 异步版
        /// </summary>
        /// <param name="sql"></param>
        /// <returns></returns>
        public async Task<List<T>> AdoQueryAsync<T>(string sql)
        {
            var fsql = GetFreeSql();
            return await fsql.Ado.QueryAsync<T>(sql);
        }

        /// <summary>
        /// Ado查询返回指定实体
        /// </summary>
        /// <param name="sql"></param>
        /// <returns></returns>
        public async Task<System.Data.DataTable> AdoQueryDataTableAsync<T>(string sql)
        {
            var fsql = GetFreeSql();
            return await fsql.Select<object>().WithSql(sql).ToDataTableAsync();
        }

        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键）- 异步版
        /// </summary>
        public async Task<bool> InsertAsync<T>(T entity) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Insert(entity).ExecuteAffrowsAsync() != 0;
        }

        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键，返回自增的Id，注意特性需要标注自增）
        /// </summary>
        public async Task<int> InsertOutIdentityAsync<T>(T entity) where T : class
        {
            var fsql = GetFreeSql();
            return Convert.ToInt32(await fsql.Insert(entity).ExecuteIdentityAsync());
        }

        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键）- 异步版
        /// </summary>
        public async Task<bool> InsertAsync<T>(List<T> enList) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Insert(enList).ExecuteAffrowsAsync() != 0;
        }


        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键，忽略指定列）- 异步版
        /// </summary>
        /*
            .IgnoreColumns(a => a.CreateTime)
            .IgnoreColumns(a => new { a.Title, a.CreateTime })
         */
        public async Task<bool> InsertAndIgnoreAsync<T>(T entity, System.Linq.Expressions.Expression<Func<T, object>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Insert(entity).IgnoreColumns(exp).ExecuteAffrowsAsync() != 0;
        }

        /// <summary>
        /// 插入新数据（插入依据：实体特性标注的主键，忽略指定列）- 异步版
        /// </summary>
        /*
            .IgnoreColumns(a => a.CreateTime)
            .IgnoreColumns(a => new { a.Title, a.CreateTime })
         */
        public async Task<bool> InsertAndIgnoreAsync<T>(List<T> enList, System.Linq.Expressions.Expression<Func<T, object>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Insert(enList).IgnoreColumns(exp).ExecuteAffrowsAsync() != 0;
        }

        /// <summary>
        /// 更新数据（更新依据：实体特性标注的主键）- 异步版
        /// </summary>
        public async Task<bool> UpdateAsync<T>(T entity) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Update<T>().SetSource(entity).ExecuteAffrowsAsync() != 0;
        }

        /// <summary>
        /// 更新数据（更新依据：实体特性标注的主键）- 异步版
        /// </summary>
        public async Task<bool> UpdateAsync<T>(List<T> enList) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Update<T>().SetSource(enList).ExecuteAffrowsAsync() != 0;
        }

        /// <summary>
        /// 删除数据（删除依据：实体特性标注的主键）- 异步版
        /// </summary>
        public async Task<bool> DeleteAsync<T>(T entity) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Delete<T>(entity).ExecuteAffrowsAsync() != 0;
        }

        /// <summary>
        /// 删除数据（删除依据：实体特性标注的主键）- 异步版
        /// </summary>
        public async Task<bool> DeleteAsync<T>(List<T> enList) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Delete<T>(enList).ExecuteAffrowsAsync() != 0;
        }

        /// <summary>
        /// 删除数据（删除依据：表达式）- 异步版
        /// </summary>
        public async Task<bool> DeleteByExpAsync<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp) where T : class
        {
            var fsql = GetFreeSql();
            var effCount = await fsql.Delete<T>().Where(exp).ExecuteAffrowsAsync();
            return effCount != 0;
        }

        /// <summary>
        /// 删除全表数据
        /// </summary>
        public async Task<bool> TruncateTableAsync<T>() where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Delete<T>().Where(x => true).ExecuteAffrowsAsync() != 0;
        }

        /// <summary>
        /// 查询数据（查询依据：表达式）- 异步版
        /// </summary>
        public async Task<List<T>> GetListAsync<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp = null) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Select<T>().WhereIf(exp != null, exp).ToListAsync();
        }

        /// <summary>
        /// 查询数据（查询依据：表达式）
        /// </summary>
        public async Task<System.Data.DataTable> GetDataTableAsync<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp = null) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Select<object>().WithSql(fsql.Select<T>().WhereIf(exp != null, exp).ToSql()).ToDataTableAsync();

        }
        /// <summary>
        /// 查询分页数据（查询依据：表达式）- 异步版
        /// </summary>
        public async Task<(List<T> List, int TotalCount)> GetPageListAsync<T>(EasyPageInput<T> input) where T : class
        {
            if (input.orderBy == null)
            {
                throw new Exception("分页必须排序！");
            }
            var fsql = GetFreeSql();
            var dataList = await fsql.Select<T>()
                            .WhereIf(input.where != null, input.where)
                            .OrderBy(input.orderBy)
                            .Page(input.PageIndex, input.PageSize)
                            .Count(out var TotalCount)
                            .ToListAsync();
            return (List: dataList, TotalCount: Convert.ToInt32(TotalCount));
        }

        /// <summary>
        /// 查询第一条数据（查询依据：表达式）- 异步版
        /// </summary>
        public async Task<T> FirstOrDefaultAsync<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Select<T>().Where(exp).ToOneAsync();
        }

        /// <summary>
        /// 查询是否存在数据（查询依据：表达式）- 异步版
        /// </summary>
        public async Task<bool> AnyAsync<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Select<T>().AnyAsync(exp);
        }

        /// <summary>
        /// 查询数据条数（查询依据：表达式）- 异步版
        /// </summary>
        public async Task<int> CountAsync<T>(System.Linq.Expressions.Expression<Func<T, bool>> exp = null) where T : class
        {
            var fsql = GetFreeSql();
            var totals = await fsql.Select<T>().WhereIf(exp != null, exp).CountAsync();
            return Convert.ToInt32(totals);
        }

        /// <summary>
        /// 查表返回单列(入参1：字段，入参2：条件) - 异步版
        /// </summary>
        public async Task<List<V>> GetSingleListAsync<T, V>(System.Linq.Expressions.Expression<Func<T, V>> method1, System.Linq.Expressions.Expression<Func<T, bool>> method2 = null) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Select<T>().WhereIf(method2 != null, method2).ToListAsync(method1);
        }

        /// <summary>
        /// 保存实体（保存依据：根据实体特性配置的主键，先删后插）- 异步版
        /// </summary>
        public async Task<bool> SaveAsync<T>(T entity) where T : class
        {
            await DeleteAsync(entity);
            return await InsertAsync(entity);
        }

        /// <summary>
        /// 保存实体（保存依据：根据实体特性配置的主键，先删后插）- 异步版
        /// </summary>
        public async Task<bool> BatchSaveAsync<T>(List<T> enlist) where T : class
        {
            await DeleteAsync(enlist);
            return await InsertAsync(enlist);
        }




        /// <summary>
        /// 【更新字段+更新值、更新条件】单字段单条件更新
        /// （update set age = 10 where id = 1)
        /// </summary>
        public async Task<bool> UpdateSetWhereAsync<T>(System.Linq.Expressions.Expression<Func<T, object>> exp, object value, System.Linq.Expressions.Expression<Func<T, bool>> expWhere) where T : class
        {
            var fsql = GetFreeSql();
            var res = await fsql.Update<T>()
                                .Set(exp, value)
                                .Where(expWhere)
                                .ExecuteAffrowsAsync() != 0;
            return res;
        }


        /// <summary>
        /// 【更新字段+更新值、更新条件】多字段单条件更新
        /// （update set age = 10,Name='小明' where id = 1)
        /// </summary>
        public async Task<bool> UpdateSetMoreWhereAsync<T>(List<(System.Linq.Expressions.Expression<Func<T, object>> exp, object value)> inputList, System.Linq.Expressions.Expression<Func<T, bool>> expWhere) where T : class
        {
            var fsql = GetFreeSql();
            var update = fsql.Update<T>();
            inputList.ToList().ForEach(item => update.Set(item.exp, item.value)); // 构造Set条件
            var res = await update.Where(expWhere).ExecuteAffrowsAsync() != 0;
            return res;
        }

        /// <summary>
        /// 【更新列表、更新字段、更新主键（可不传）】多字段多条件更新
        /// （update set age = 10,Name='小明' where id = 1 and pid = 10;
        ///     update set age = 11,Name='小红' where id = 2 and pid = 20;)
        /// </summary>
        /// <param name="enList">数据</param>
        /// <param name="cols">字段</param>
        /// <param name="keys">指定更新的键（不传则默认根据IsPrimary特性标注的字段作更新）</param>
        /// <returns></returns>
        public async Task<bool> UpdateOnlyColumnsAsync<T>(List<T> enList, System.Linq.Expressions.Expression<Func<T, object>> cols, System.Linq.Expressions.Expression<Func<T, object>>? keys = null) where T : class
        {
            /*
             示例：
             fsql.Update<Student>().SetSource(enList,x=>new { x.id,x.pid })
                                  .UpdateColumns(x => new { x.age ,x.pid})
                                  .ExecuteAffrows() != 0;
             */
            var fsql = GetFreeSql();
            var update = fsql.Update<T>();
            if (keys == null)
            {
                return await update.SetSource(enList)
                            .UpdateColumns(cols)
                            .ExecuteAffrowsAsync() != 0;
            }
            return await update.SetSource(enList, keys)
                                .UpdateColumns(cols)
                                .ExecuteAffrowsAsync() != 0;
        }

        /// <summary>
        /// 获取单字段最大值，返回object类型 - 异步版
        /// </summary>
        public async Task<object> MaxAsync<T>(System.Linq.Expressions.Expression<Func<T, object>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Select<T>().MaxAsync(exp);
        }

        /// <summary>
        /// 获取单字段最小值，返回object类型 - 异步版
        /// </summary>
        public async Task<object> MinAsync<T>(System.Linq.Expressions.Expression<Func<T, object>> exp) where T : class
        {
            var fsql = GetFreeSql();
            return await fsql.Select<T>().MinAsync(exp);
        }
        #endregion
    }

    #region 实体、枚举
    public class EasyPageInput<T> where T : class
    {
        /// <summary>
        /// 分页查询条件
        /// </summary>
        public System.Linq.Expressions.Expression<Func<T, bool>> where { get; set; } = null;
        /// <summary>
        /// 分页排序条件
        /// </summary>
        public System.Linq.Expressions.Expression<Func<T, object>> orderBy { get; set; }
        /// <summary>
        /// 第几页
        /// </summary>
        public int PageIndex { get; set; } = 1;
        /// <summary>
        /// 一页多少条
        /// </summary>
        public int PageSize { get; set; } = 100000;

    }

    /// <summary>
    /// 枚举-输出内容(0:仅控制台,1:仅调试台,2:都输出,3:都不输出)
    /// </summary>
    [System.ComponentModel.Description("输出内容")]
    public enum EnumPrint
    {
        /// <summary>
        ///仅控制台
        /// </summary>
        [System.ComponentModel.Description("仅控制台")]
        OnlyConsoleOnly = 0,
        /// <summary>
        ///仅调试台
        /// </summary>
        [System.ComponentModel.Description("仅调试台")]
        OnlyDebug = 1,
        /// <summary>
        ///都输出
        /// </summary>
        [System.ComponentModel.Description("都输出")]
        All = 2,
        /// <summary>
        ///都不输出
        /// </summary>
        [System.ComponentModel.Description("都不输出")]
        None = 3,
    }

    #endregion

    #region 单例写法参考
    public class EasyCrudSingleton
    {
        // 使用 Lazy<T> 来保证延迟初始化和线程安全
        //Lazy<T> 通过内部的机制确保在多线程环境下的安全性，而且在首次访问时才会初始化对象实例，从而避免了重复创建和资源浪费。
        private static readonly Lazy<EasyCrud> lazyInstance = new Lazy<EasyCrud>(() =>
        {
            // 配置实例
            return new EasyCrud(type:DataType.Sqlite,InitializeSQL:Consts.sql);
        });

        // 获取单例
        public static EasyCrud Instance => lazyInstance.Value;

        // 私有构造函数防止初始化
        private EasyCrudSingleton()
        {

        }
    }
    #endregion
}

